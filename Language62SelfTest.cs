using System.Diagnostics;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace CtrlZed;

public partial class MainWindow
{
    void VerifyLanguage62(StringBuilder report)
    {
        var failures=new List<Exception>();
        void Test(string name,Action check)
        {
            try{check();report.AppendLine("PASS: "+name);}
            catch(Exception ex){failures.Add(ex);report.AppendLine("FAIL: "+name+" — "+ex);}
        }
        Test("Local mentions and email exclusion",()=>{
            if(!Tags66("a@b.uk @[Mary Smith] @John @john").SequenceEqual(new[]{"Mary Smith","John"}))
                throw new Exception("Incorrect mentions");
        });
        Test("Multiple print row groups",()=>{
            var table=new Table();
            TableDetails.Headings(table,1);
            var expected=new List<TableRow>();
            for(int i=0;i<3;i++){
                var group=new TableRowGroup();table.RowGroups.Add(group);
                var row=new TableRow();row.Cells.Add(new TableCell(new Paragraph(new Run(i.ToString()))));
                group.Rows.Add(row);expected.Add(row);
            }
            RepeatingTableHeadings.JoinGroups66(table);
            if(table.RowGroups.Count!=1 || !table.RowGroups[0].Rows.SequenceEqual(expected) || TableDetails.HeadingCount(table)!=1)
                throw new Exception("Print rows reordered");
        });
        Test("Comment runs, local mentions and safe report rendering",()=>{
            var para=new Paragraph();
            CommentStyle67.Populate(para.Inlines,"@Jo <&","18@P47");
            var saved=CommentStyle67.Read(new FlowDocument(para));
            if(saved.Text!="@Jo <&" || saved.Mask!="18@P47")throw new Exception("Formatting lost");
            var note=new ReviewEntry(ReviewKind.Comment,0,2,saved.Text,"<Pat>",DateTime.MinValue){NoteStyle=saved.Mask};
            var html=Report67(new[]{new Note66(note,null,note.Author,note.Text,Tags66(note.Text))});
            if(!html.Contains("<sub>")||!html.Contains("<sup>")||!html.Contains("<s>")||!html.Contains("&lt;Pat&gt;")||!html.Contains("<strong>@</strong>")||!html.Contains("&amp;")||html.Contains("<Pat>"))
                throw new Exception("Report formatting or escaping");
        });
        Test("Manuscript strikeout toggle preserves underline",()=>{
            var run681=new Run("Test"){TextDecorations=TextDecorations.Underline};
            SentenceSetDocument(new FlowDocument(new Paragraph(run681)),EditorViewMode.Continuous);
            Editor.Selection.Select(run681.ContentStart,run681.ContentEnd);
            foreach(bool expected in new[]{true,false})
            {
                Strike681(this,new RoutedEventArgs());
                var flags=Editor.Selection.GetPropertyValue(Inline.TextDecorationsProperty) as TextDecorationCollection;
                if(flags==null || !flags.Any(t=>t.Location==TextDecorationLocation.Underline) ||
                   flags.Any(t=>t.Location==TextDecorationLocation.Strikethrough)!=expected)
                    throw new Exception("Incorrect strikeout state");
            }
        });
        Test("Review links and printable HTML",()=>{
            var body69="See (https://example.org/A_(B)?q=1&n=2). file:///tmp/no https://a:b@example.org";
            var pieces69=ReviewLinks69.Split(body69,null).ToArray();
            if(string.Concat(pieces69.Select(x=>x.Value))!=body69 ||
               pieces69.Single(x=>x.Url!=null).Value!="https://example.org/A_(B)?q=1&n=2")
                throw new Exception("Link recognition");
            var entry69=new ReviewEntry(ReviewKind.Comment,0,0,body69,"Test",DateTime.MinValue);
            var html69=Report67(new[]{new Note66(entry69,null,entry69.Author,body69,Array.Empty<string>())});
            if(!html69.Contains("href=\"https://example.org/A_(B)?q=1&amp;n=2\"") || html69.Contains("href=\"file:"))
                throw new Exception("Report links");
        });
        Test("Report picture isolation",()=>{
            var picture=ReviewThreadsSelfTest.Sample70();
            var parent=new ReviewEntry(ReviewKind.Comment,0,0,"Look","Jo",DateTime.UtcNow){Picture70=picture};
            var child=new ReviewReply("Thanks","Pat",DateTime.UtcNow);
            var note=new Note66(parent,null,parent.Author,parent.Text,Array.Empty<string>());
            var answer=new Note66(parent,child,child.Author,child.Text,Array.Empty<string>());
            if(!Report67(new[]{note}).Contains("data:image/png;base64,"+picture) || Report67(new[]{answer}).Contains("<img"))
                throw new Exception("Incorrect report attachment");
        });
        Test("Labelled links and attachment ordering",()=>{
            var label=ReviewLinks69.Split("[Guide](https://example.org/part_(one))",null).Single();
            if(label.Value!="Guide" || label.Url?.AbsolutePath!="/part_(one)")throw new Exception("Label or destination lost");
            if(!ReviewPicture70.Pictures("first.second").SequenceEqual(new[]{"first","second"}))throw new Exception("Order lost");
            var image=ReviewThreadsSelfTest.Sample70();
            var message=new ReviewEntry(ReviewKind.Comment,0,0,"[Guide](https://example.org/)","Jo",DateTime.UtcNow){Picture70=image+"."+image};
            var output=Report67(new[]{new Note66(message,null,"Jo",message.Text,Array.Empty<string>())});
            if(!output.Contains(">Guide</a>") || output.Split("<img ").Length!=3)throw new Exception("Report missing pictures or link");
        });
        Test("Comment colour, highlight and point size",()=>{
            var para72=new Paragraph();
            var styles72=new string((char)('0'+128+512+5*2048),4);
            CommentStyle67.Populate(para72.Inlines,"Test",styles72);
            var saved72=CommentStyle67.Read(new FlowDocument(para72));
            if(saved72.Mask!=styles72 || CommentStyle67.Css(styles72[0]-'0')!="color:#0070C0;background-color:#FFFF00;font-size:14pt;")
                throw new Exception("Comment styles lost");
        });
        Test("Separate Word copy, picture decisions, header and retained text change",()=>{
            using var buffer73=new System.IO.MemoryStream();
            using(var zip=new System.IO.Compression.ZipArchive(buffer73,System.IO.Compression.ZipArchiveMode.Create,true))
            {
                void Add(string path,string body){
                    using var output=new System.IO.StreamWriter(zip.CreateEntry(path).Open());
                    output.Write("<w:document xmlns:w='http://schemas.openxmlformats.org/wordprocessingml/2006/main'><w:p>"+body+"</w:p></w:document>");
                }
                Add("word/document.xml","<w:pPr><w:jc w:val='left'/><w:pPrChange><w:pPr><w:jc w:val='right'/></w:pPr></w:pPrChange></w:pPr><w:ins><w:r><w:drawing><w:pic/></w:drawing></w:r></w:ins><w:ins><w:r><w:t>Keep</w:t></w:r></w:ins>");
                Add("word/header1.xml","<w:r><w:rPr><w:b/><w:rPrChange><w:rPr/></w:rPrChange></w:rPr></w:r>");
            }
            var data73=buffer73.ToArray();
            var rows73=WordDecisions73.Read(data73).SelectMany(p=>WordDecisions73.Scan(p.Key,p.Value)).ToArray();
            foreach(var row in rows73)if(row.Supported)row.Decision=row.Location.Contains("header")?"Accept":"Reject";
            var result73=WordDecisions73.Read(WordDecisions73.Build(data73,rows73));
            var body73=result73["word/document.xml"].ToString();
            if(rows73.Length!=4 || !body73.Contains("right") || !body73.Contains("Keep") || body73.Contains("drawing") ||
               result73["word/header1.xml"].ToString().Contains("rPrChange") || !WordDecisions73.Read(data73)["word/document.xml"].ToString().Contains("drawing"))
                throw new Exception("Unexpected Word decisions");
        });
        Test("View fitting and built-in Actions",()=>{
            if(FitScale63(1.25,402,800)!=0.5 || FitScale63(1.25,1400,800)!=1.25 ||
               FitScale63(.75,1000,800)!=.75)throw new Exception("Incorrect fitted zoom");
            var previous=FitMargins63.IsChecked;
            var width=Editor.Document.PageWidth;
            var preferred=zoomPercent;
            try
            {
                FitMargins63.IsChecked=true;
                ApplyZoom();
                FitMargins63.IsChecked=false;
                ApplyZoom();
                if(!width.Equals(Editor.Document.PageWidth) || zoomPercent!=preferred ||
                   PageBorder.LayoutTransform.Value.M11!=preferred/100.0)
                    throw new Exception("Zoom or document width changed");
            }
            finally { FitMargins63.IsChecked=previous; ApplyZoom(); }
            ActionsRoot63.Items.Add(new MenuItem{Tag=new MacroMenuTag("Command",1)});
            RemoveDynamicMacroItems(MainMenu.Items);
            if(!MainMenu.Items.Contains(ActionsRoot63) || ActionsRoot63.Items.Count!=1)
                throw new Exception("Actions lost its permanent command");
            RefreshMacroMenus();
            RefreshMacroMenus();
            if(MainMenu.Items.OfType<MenuItem>().Count(i=>NormalisedMenuHeader(i.Header)=="Actions")!=1)
                throw new Exception("Duplicate Actions menu");
        });
        Test("Repeat list and nested table in print heading",()=>{
            var outer=new TableRow();
            var cell=new TableCell();
            outer.Cells.Add(cell);
            var list=new List{MarkerStyle=TextMarkerStyle.Decimal,StartIndex=3};
            list.ListItems.Add(new ListItem(new Paragraph(new Run("First"))));
            cell.Blocks.Add(list);
            var nested=new Table();
            var group=new TableRowGroup();
            nested.RowGroups.Add(group);
            var row=new TableRow();
            group.Rows.Add(row);
            row.Cells.Add(new TableCell(new Paragraph(new Run("Inner"))));
            cell.Blocks.Add(nested);
            var clone=RepeatingTableHeadings.CopyRow(outer).Cells[0];
            if(clone.Blocks.FirstBlock is not List numbered || numbered.StartIndex!=3 ||
               clone.Blocks.LastBlock is not Table child || child==nested ||
               !new TextRange(child.ContentStart,child.ContentEnd).Text.Contains("Inner"))
                throw new Exception("Lost heading content");
        });
        Test("Local variants, dates, units, names, repetition and exceptions",ConsistencyEngine62SelfTest.Verify);
        Test("Rich destinations, stale text, review tracking and one-step Undo",VerifyOccurrences62);
        Test("Document dictionary, local spelling, native and encrypted save and recovery",VerifyDictionary62);
        Test("Consistency pane, navigation, preferences, replacements, exceptions and Undo",VerifyConsistencyPane62);
        Test("Sentiment Rephraser, Writing Mode, selected text privacy, preview and Undo",VerifySentiment62);
        if(failures.Count>0)throw new AggregateException(failures);
    }

    void VerifyConsistencyPane62()
    {
        static void Check(bool ok,string why)=>RequireReliability(ok,"Consistency pane — "+why);
        static void Click(Button button)
        {
            Check(button.IsEnabled,button.Name+" is disabled.");
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }
        var original=Editor.Document;
        var dictionary=CaptureDocumentLanguage62();
        var state=(dirty,suppressDirty);
        try
        {
            var doc=new FlowDocument{FontFamily=new FontFamily("Calibri"),FontSize=17};
            void Line(string text,int size=17)=>doc.Blocks.Add(new Paragraph(new Run(text))
            {
                FontSize=size,FontWeight=size>17?FontWeights.SemiBold:FontWeights.Normal,
                Foreground=size>17?Brushes.Teal:Brushes.DarkSlateGray,Margin=new Thickness(0,0,0,12)
            });
            Line("Notes from the estuary",30);
            Line("The old harbour",22);
            Line("Beatrice watched the colour of the water change as the tide turned. A line of small boats lay against the harbour wall.");
            Line("The notice at the gate gave the date as 14 June 1924. The pier was 24 m long, with a ladder every 6m.");
            Line("An entry in the log",22);
            Line("By the time we entered the harbor, the color had faded from the sky. Beatrice dated the entry 15/06/1924.");
            Line("The color returned just before dawn. We sent a message to the harbour office.");
            Editor.Document=doc;ApplyPage();ResetReview();ReplaceDocumentLanguage62(null);
            suppressDirty=false;dirty=false;PumpInput();
            string Text()=>new TextRange(doc.ContentStart,doc.ContentEnd).Text;
            var before=Text();
            var review=MainMenu.Items.OfType<MenuItem>().Single(i=>Equals(i.Tag,"CtrlZedReviewMenu"));
            var menu=review.Items.OfType<MenuItem>().Single(i=>Equals(i.Tag,"CtrlZedConsistency62"));
            menu.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            var controller=consistency62??throw new InvalidOperationException("Check Consistency did not open.");
            var view=controller.View;
            void Wait()
            {
                var timer=Stopwatch.StartNew();
                do{PumpInput();}while(controller.Busy && timer.ElapsedMilliseconds<8000);
                Check(!controller.Busy,"the local scan did not finish.");
                UpdateLayout();
            }
            Wait();
            Check(view.Groups.Items.Count>=4 && !dirty && Text()==before,"missing findings or scan modified text. "+view.Notice.Text);
            void Pick(string category,string term)
            {
                var group=view.Groups.Items.Cast<ConsistencyGroup62>().Single(g=>g.Category==category && g.Hits.Any(h=>h.Text==term));
                view.Groups.SelectedItem=group;view.Groups.ScrollIntoView(group);PumpInput();
            }
            Pick("Spelling","colour");
            Check(view.Occurrences.Items.Count==3 && view.Variants.Items.Count==2,"occurrences or variants missing.");
            int choice=Enumerable.Range(0,view.Variants.Items.Count).Single(i=>{
                var item=view.Variants.Items[i];
                return item.GetType().GetProperty("Value")?.GetValue(item) as string=="colour";
            });
            view.Variants.SelectedIndex=choice;
            view.Occurrences.SelectedIndex=1;
            Click(view.GoTo);PumpInput();
            Check(Editor.Selection.Text=="color" && !dirty,"navigation missed the selected word.");
            CaptureReliabilityWindow(this,"CtrlZed62Consistency.png");
            Click(view.Prefer);Wait();
            Check(Lexicon62.Preferred.Values.Contains("colour") && Text()==before && dirty,"preference changed text or failed to persist.");
            Pick("Spelling","colour");
            Click(view.ReplaceAll);Wait();
            Check(!Text().Contains("color") && Text().Contains("harbor"),"bulk replacement crossed groups or missed an occurrence.");
            Editor.Undo();PumpInput();
            Check(Text()==before && !view.ReplaceAll.IsEnabled,"Undo failed or stale destinations remained enabled.");
            Click(view.ScanButton);Wait();Pick("Spelling","colour");
            view.Occurrences.SelectedIndex=1;
            Click(view.Skip);Check(view.Occurrences.Items.Count==2,"Ignore once failed.");
            Click(view.ReplaceAll);Wait();
            Check(Text().Split("color").Length==2,"an ignored occurrence was changed.");
            Pick("Dates","14 June 1924");
            Check(view.Changes.Visibility==Visibility.Collapsed,"date replacement was offered.");
            Click(view.Ignore);Wait();
            Check(!view.Groups.Items.Cast<ConsistencyGroup62>().Any(g=>g.Category=="Dates") && Lexicon62.Ignored.Count==1,
                "ignored date group reappeared.");
            ShowReview();
            Check(consistency62==null && marks!=null,"the review pane did not switch cleanly.");
            CloseReview();
        }
        finally
        {
            CloseConsistency62();
            if(marks!=null)CloseReview();
            Editor.Document=original;ApplyPage();ResetReview();
            ReplaceDocumentLanguage62(dictionary);
            (dirty,suppressDirty)=state;UpdateTitle();
        }
    }
}
