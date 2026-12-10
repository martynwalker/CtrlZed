using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;

namespace CtrlZed;

internal static class DocumentAddress
{
    internal static bool Allowed(Uri? uri)=>uri is {IsAbsoluteUri:true} &&
        (uri.Scheme=="mailto" ? uri.AbsoluteUri.Length>7 :
         (uri.Scheme=="http" || uri.Scheme=="https") && uri.Host.Length>0 && uri.UserInfo.Length==0);

    internal static Uri? Parse(string input)
    {
        var value=input.Trim();
        if(value.Length==0 || value.Any(char.IsControl) || value.Contains('\\'))return null;
        if(!value.Contains("://") && !value.StartsWith("mailto:",StringComparison.OrdinalIgnoreCase))
        {
            if(value.Contains('@') && !value.Contains('/'))value="mailto:"+value;
            else if(value.Split('/')[0].Contains('.'))value="https://"+value;
            else return null;
        }
        return Uri.TryCreate(value,UriKind.Absolute,out var uri) && Allowed(uri)?uri:null;
    }
}

public partial class MainWindow
{
    static Hyperlink? LinkAt(TextPointer? position)
    {
        for(var parent=position?.Parent as TextElement;parent!=null;parent=parent.Parent as TextElement)
            if(parent is Hyperlink link)return link;
        return null;
    }

    bool FollowDocumentLink(MouseButtonEventArgs e)
    {
        if(Keyboard.Modifiers!=ModifierKeys.Control)return false;
        var uri=LinkAt(Editor.GetPositionFromPoint(e.GetPosition(Editor),false))?.NavigateUri;
        if(uri==null)return false;
        e.Handled=true;
        if(!DocumentAddress.Allowed(uri)){Status.Text="Only web and email links can be opened.";return true;}
        try{Process.Start(new ProcessStartInfo(uri.AbsoluteUri){UseShellExecute=true});}
        catch(Exception ex){MessageBox.Show(this,ex.Message,"Open hyperlink");}
        return true;
    }

    void Hyperlink_Click(object sender,RoutedEventArgs args)=>EditDocumentLink();

    void EditDocumentLink()
    {
        if(Editor.IsReadOnly)return;
        var start=Editor.Selection.Start;
        var end=Editor.Selection.End;
        // A Word-style selection may include the final paragraph mark.
        if(start.Paragraph is {} paragraph && end.CompareTo(paragraph.ContentEnd)>0 &&
           new TextRange(paragraph.ContentEnd,end).Text.TrimEnd('\r','\n').Length==0)
            end=paragraph.ContentEnd;
        var existing=LinkAt(start);
        for(var p=start;p!=null && p.CompareTo(end)<0;p=p.GetNextContextPosition(LogicalDirection.Forward))
        {
            if(p.Paragraph!=start.Paragraph || p.GetPointerContext(LogicalDirection.Forward)==TextPointerContext.EmbeddedElement)
            {
                MessageBox.Show(this,"Select text within one paragraph.","Hyperlink");
                return;
            }
            if(LinkAt(p) is {} found)existing=found;
        }
        if(existing!=null)
        {
            if(start.CompareTo(existing.ElementStart)<0 && new TextRange(start,existing.ElementStart).Text.Length>0 ||
               end.CompareTo(existing.ElementEnd)>0 && new TextRange(existing.ElementEnd,end).Text.Length>0)
            {
                MessageBox.Show(this,"Select just one existing link, or remove it before linking more text.","Hyperlink");
                return;
            }
            start=existing.ContentStart;
            end=existing.ContentEnd;
        }
        string original=new TextRange(start,end).Text;
        var panel=new StackPanel{Margin=new Thickness(18)};
        var window=new Window{Title=existing==null?"Insert Hyperlink":"Edit Hyperlink",Owner=this,
            WindowStartupLocation=WindowStartupLocation.CenterOwner,Width=470,SizeToContent=SizeToContent.Height,
            ResizeMode=ResizeMode.NoResize,Content=panel};
        TextBox Field(string title,string value)
        {
            panel.Children.Add(new TextBlock{Text=title});
            var field=new TextBox{Text=value,Margin=new Thickness(0,4,0,12),Padding=new Thickness(4)};
            panel.Children.Add(field);
            return field;
        }
        var label=Field("Text to display",original);
        var address=Field("Web or email address",existing?.NavigateUri?.OriginalString ?? (DocumentAddress.Parse(original)!=null?original:""));
        panel.Children.Add(new TextBlock{Text="Ctrl+click the linked text to open the address."});
        var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
        panel.Children.Add(buttons);
        Button Add(string text)
        {
            var b=new Button{Content=text,MinWidth=86,Padding=new Thickness(8,4,8,4),Margin=new Thickness(6,16,0,0)};
            buttons.Children.Add(b);
            return b;
        }
        bool remove=false;
        Uri? uri=null;
        if(existing!=null)Add("Remove Link").Click+=(_,_)=>{remove=true;window.DialogResult=true;};
        var ok=Add("OK");
        ok.IsDefault=true;
        ok.Click+=(_,_)=>{
            uri=DocumentAddress.Parse(address.Text);
            if(uri==null)
            {
                MessageBox.Show(window,"Enter a web address such as example.org or an email address.","Hyperlink");
                address.Focus();
                return;
            }
            window.DialogResult=true;
        };
        Add("Cancel").IsCancel=true;
        window.ContentRendered+=(_,_)=>{address.Focus();address.SelectAll();};
        if(window.ShowDialog()!=true)return;
        Editor.Focus();
        var display=string.IsNullOrWhiteSpace(label.Text)?address.Text.Trim():label.Text;
        try
        {
            if(remove)RemoveDocumentLink(existing!);
            else SetDocumentLink(start,end,existing,display,uri!);
            MarkDirty(remove?"Link removed.":"Ctrl+click to open the link.");
        }
        catch(Exception ex) when(ex is ArgumentException or InvalidOperationException)
        {
            MessageBox.Show(this,ex.Message,"Hyperlink");
        }
    }

    void SetDocumentLink(TextPointer start,TextPointer end,Hyperlink? existing,string display,Uri uri)
    {
        Editor.BeginChange();
        try
        {
            var link=existing;
            if(link==null && start.CompareTo(end)==0)
            {
                link=new Hyperlink(new Run(display),start);
            }
            else link??=new Hyperlink(start,end);
            var range=new TextRange(link.ContentStart,link.ContentEnd);
            if(range.Text!=display)range.Text=display;
            link.NavigateUri=uri;
            Editor.CaretPosition=link.ElementEnd;
        }
        finally{Editor.EndChange();}
    }

    void RemoveDocumentLink(Hyperlink link)
    {
        var siblings=link.SiblingInlines!;
        Editor.BeginChange();
        try
        {
            while(link.Inlines.FirstInline is {} child)
            {
                link.Inlines.Remove(child);
                siblings.InsertBefore(link,child);
            }
            siblings.Remove(link);
        }
        finally{Editor.EndChange();}
    }
}
