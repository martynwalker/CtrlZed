using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace CtrlZed;

internal sealed record ReviewReply(string Text,string Author,DateTime Utc)
{
    public string Id {get;init;}=Guid.NewGuid().ToString("N");
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? Picture70 {get;init;}
    public string NoteStyle {get;init;}="";
    public string? ParentId {get;init;}
    public bool Resolved {get;init;}
}

internal static class ReviewThreads
{
    // Replies belong to the root's manuscript range. Parents always come
    // before their children, including when a Word file arrives out of order.
    internal static void Check(ReviewEntry x)
    {
        if(x.Replies==null || x.Kind!=ReviewKind.Comment && x.Replies.Length>0)
            throw new InvalidDataException("A comment thread has no valid anchor.");
        if(x.Replies.Length==0)return;
        var seen=new HashSet<string>();
        foreach(var r in x.Replies)
            if(r==null || r.Author==null || r.Text==null || string.IsNullOrWhiteSpace(r.Id) || r.Id==x.Id ||
               r.ParentId!=null && !seen.Contains(r.ParentId) || !seen.Add(r.Id))
                throw new InvalidDataException("A reply has no unique identifier or valid parent. Keep the original document.");
    }

    // Shared review snapshots must never see a subsequent edit.
    internal static ReviewEntry DeleteReply(ReviewEntry x,ReviewReply removed)=>x with
    {
        Replies=x.Replies.Where(r=>r.Id!=removed.Id)
            .Select(r=>r.ParentId==removed.Id?r with {ParentId=removed.ParentId}:r).ToArray()
    };

    internal static ReviewEntry Resolve(ReviewEntry x)=>x with
    {
        Resolved=!x.Resolved,Replies=x.Replies.Select(r=>r with {Resolved=!x.Resolved}).ToArray()
    };
}

public partial class MainWindow
{
    Button? replyNote;
    ListBox? threadMessages;
    sealed record ThreadRow(string Byline,string Text,ReviewReply? Reply,string Mask,string? Picture)
    {
        public FrameworkElement Styled {get{
            var block=new TextBlock{TextWrapping=TextWrapping.Wrap};
            ReviewLinks69.Display(block.Inlines,Text,Mask);
            if(Picture==null)return block;
            var stack=new StackPanel();stack.Children.Add(block);stack.Children.Add(ReviewPicture70.Tile(Picture));return stack;
        }}
    }

    ListBox CreateThreadView()
    {
        var list=new ListBox{Height=146,Margin=new Thickness(0,8,0,4),Background=Brushes.LightYellow,
            HorizontalContentAlignment=HorizontalAlignment.Stretch};
        AutomationProperties.SetName(list,"Comment and replies");
        ScrollViewer.SetHorizontalScrollBarVisibility(list,ScrollBarVisibility.Disabled);
        VirtualizingPanel.SetScrollUnit(list,ScrollUnit.Pixel);
        var panel=new FrameworkElementFactory(typeof(StackPanel));
        panel.SetValue(FrameworkElement.MarginProperty,new Thickness(4,5,4,5));
        foreach(var key in new[]{nameof(ThreadRow.Byline),nameof(ThreadRow.Text)})
        {
            if(key==nameof(ThreadRow.Text)){
                var body=new FrameworkElementFactory(typeof(ContentPresenter));
                body.SetBinding(ContentPresenter.ContentProperty,new Binding(nameof(ThreadRow.Styled)));
                panel.AppendChild(body);continue;
            }
            var line=new FrameworkElementFactory(typeof(TextBlock));
            line.SetBinding(TextBlock.TextProperty,new Binding(key));
            line.SetValue(TextBlock.TextWrappingProperty,TextWrapping.Wrap);
            if(key==nameof(ThreadRow.Byline))line.SetValue(TextBlock.FontWeightProperty,FontWeights.SemiBold);
            panel.AppendChild(line);
        }
        list.ItemTemplate=new DataTemplate{VisualTree=panel};
        list.SelectionChanged+=(_,_)=>UpdateThreadButtons();
        list.CommandBindings.Add(new CommandBinding(ApplicationCommands.Copy,(_,e)=>
        {
            if(list.SelectedItem is not ThreadRow row)return;
            e.Handled=true;
            try{Clipboard.SetText(row.Text.ReplaceLineEndings());}
            catch(System.Runtime.InteropServices.ExternalException){Status.Text="The clipboard is busy. Try copying again.";}
        },(_,e)=>e.CanExecute=list.SelectedItem is ThreadRow));
        return threadMessages=list;
    }

    void DisplayThread(ReviewEntry? x)
    {
        var list=threadMessages!;
        detail!.Visibility=x==null?Visibility.Visible:Visibility.Collapsed;
        list.Visibility=((Panel)replyNote!.Parent).Visibility=x==null?Visibility.Collapsed:Visibility.Visible;
        if(x==null){list.ItemsSource=null;list.Tag=null;return;}
        resolveNote!.Content=x.Resolved?"Reopen":"Resolve";
        resolveNote.ToolTip=x.Resolved?"Reopen this thread":"Resolve this thread";
        resolveNote.IsEnabled=!Editor.IsReadOnly;
        var previous=list.Tag as ReviewEntry;
        // Moving an anchor while typing does not change the discussion.
        if(previous?.Id==x.Id && previous.Picture70==x.Picture70 && previous.Text==x.Text && previous.NoteStyle==x.NoteStyle && previous.Author==x.Author &&
           previous.Utc==x.Utc && ReferenceEquals(previous.Replies,x.Replies))
        {
            UpdateThreadButtons();return;
        }
        string? selected=previous?.Id==x.Id?(list.SelectedItem as ThreadRow)?.Reply?.Id:null;
        static string Byline(string name,DateTime date)=>name+(date==DateTime.MinValue?"":date.ToLocalTime().ToString("   d MMM yyyy HH:mm"));
        var rows=new List<ThreadRow>{new(Byline(x.Author,x.Utc),x.Text,null,x.NoteStyle,x.Picture70)};
        static string Excerpt(string text)
        {
            int n=Math.Min(32,text.Length);
            if(n>0 && char.IsHighSurrogate(text[n-1]))n--;
            return text[..n].ReplaceLineEndings(" ")+(n==text.Length?"":"…");
        }
        var parents=new Dictionary<string,ReviewReply>();
        foreach(var reply in x.Replies)
        {
            var parent=reply.ParentId==null?null:parents[reply.ParentId];
            var link="Reply to "+(parent?.Author??x.Author)+" · “"+Excerpt(parent?.Text??x.Text)+"”";
            rows.Add(new(Byline(reply.Author,reply.Utc)+"\n"+link,reply.Text,reply,reply.NoteStyle,reply.Picture70));
            parents.Add(reply.Id,reply);
        }
        list.Tag=x;
        list.ItemsSource=rows;
        SelectThreadMessage(selected);
    }

    void SelectThreadMessage(string? id)
    {
        var list=threadMessages!;
        if(list.Items.Count==0)return;
        list.SelectedItem=list.Items.OfType<ThreadRow>().FirstOrDefault(r=>r.Reply?.Id==id)??list.Items[0];
        list.ScrollIntoView(list.SelectedItem);
    }

    void UpdateThreadButtons()
    {
        var row=threadMessages?.SelectedItem as ThreadRow;
        var x=marks?.SelectedItem as ReviewEntry;
        var target=row?.Reply==null?"comment":"reply";
        editNote!.IsEnabled=deleteNote!.IsEnabled=row!=null && !Editor.IsReadOnly;
        editNote.ToolTip="Edit this "+target;
        deleteNote.ToolTip=row?.Reply==null?"Delete this comment and all its replies":"Delete this reply";
        replyNote!.IsEnabled=editNote.IsEnabled && x?.Resolved==false;
        replyNote.ToolTip=x?.Resolved==true?"Reopen this thread to reply":"Reply to this "+target;
        ToolTipService.SetShowOnDisabled(replyNote,true);
    }

    void EditThread(ReviewEntry x,string action)
    {
        if(threadMessages?.SelectedItem is not ThreadRow selected)return;
        var r=selected.Reply;
        var i=ReviewData.Entries.IndexOf(x);
        if(i<0)return;
        ReviewEntry replacement;
        string? select=r?.Id;
        string status;
        switch(action)
        {
            case "reply":
                if(x.Resolved)return;
                string? message=NoteDialog("",out var replyStyle,out var picture70,"Reply to "+(r?.Author??x.Author));
                if(message==null)return;
                var reply=new ReviewReply(message,Reviewer,DateTime.UtcNow){ParentId=r?.Id,NoteStyle=replyStyle,Picture70=picture70};
                replacement=x with {Replies=x.Replies.Append(reply).ToArray()};
                select=reply.Id;
                status="Reply added.";
                break;
            case "edit":
                string? text=NoteDialog(selected.Text,out var editStyle,out var edited70,r==null?null:"Edit reply",selected.Mask,selected.Picture);
                if(text==null || text==selected.Text && editStyle==selected.Mask && edited70==selected.Picture)return;
                replacement=r==null?x with {Text=text,NoteStyle=editStyle,Picture70=edited70}:x with
                    {Replies=x.Replies.Select(a=>a.Id==r.Id?a with {Text=text,NoteStyle=editStyle,Picture70=edited70}:a).ToArray()};
                status=r==null?"Comment updated.":"Reply updated.";
                break;
            case "delete":
                if(r==null)
                {
                    if(!ConfirmReview(x.Replies.Length==0?"Delete this comment?":"Delete this comment and all its replies?"))return;
                    CommitReviewEdit(()=>ReviewData.Entries.RemoveAt(i),"Comment deleted.");
                    return;
                }
                if(!ConfirmReview("Delete this reply? Any replies to it will remain in the discussion."))return;
                replacement=ReviewThreads.DeleteReply(x,r);
                select=r.ParentId;
                status="Reply deleted.";
                break;
            case "resolve":
                replacement=ReviewThreads.Resolve(x);
                status=x.Resolved?"Thread reopened.":"Thread resolved.";
                break;
            default:return;
        }
        CommitReviewEdit(()=>ReviewData.Entries[i]=replacement,status);
        SelectThreadMessage(select);
    }
}
