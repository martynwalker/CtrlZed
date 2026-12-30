using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Threading;
using System.Xml.Linq;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using W=DocumentFormat.OpenXml.Wordprocessing;
using W15=DocumentFormat.OpenXml.Office2013.Word;

namespace CtrlZed;

internal static class ReviewThreadsSelfTest
{
    static void Check(bool ok,string what)
    {
        if(!ok)throw new InvalidOperationException("Comment threads: "+what);
    }
    static void Invalid(Action action,string what)
    {
        try{action();}catch(InvalidDataException){return;}
        throw new InvalidOperationException("Comment threads accepted "+what);
    }
    internal static string Sample70()
    {
        var source=System.Windows.Media.Imaging.BitmapSource.Create(2,1,96,96,System.Windows.Media.PixelFormats.Bgra32,null,
            new byte[]{0,0,255,255,255,0,0,255},8);
        return ReviewPicture70.Encode(source);
    }
    internal static void Run()
    {
        string file=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".docx");
        try
        {
            // Independent fixture. Only the root has a body anchor. The nested
            // reply precedes its parent, which spans two paragraphs.
            Fixture(file,"0000000A");
            var doc=DocxInterop.Load(file);
            var state=ManuscriptReview.For(doc);
            static void Inspect(ReviewEntry x)
            {
                Check(x.Start==0 && x.End==4 && x.Resolved && x.Author=="Alex" && x.Text=="Name?","root anchor");
                Check(x.Replies.Length==2 && x.Replies[0].Author=="Jo" && x.Replies[0].Text=="Boat\nTern" &&
                    x.Replies[0].ParentId==null && x.Replies[1].ParentId==x.Replies[0].Id &&
                    x.Replies[1].Author=="Pat" && x.Replies[1].NoteStyle==new string((char)('O'+128+512+5*2048),6) && x.Replies[1].Text=="Agreed" &&
                    x.Replies[1].Utc==new DateTime(2026,12,1,8,20,0,DateTimeKind.Utc),"authors, time, text or reply parent");
            }
            var root=state.Entries.Single();
            Inspect(root);
            var removed=ReviewThreads.DeleteReply(root,root.Replies[0]);
            Check(removed.Replies.Single().ParentId==null && removed.Replies[0].Author=="Pat","deleting a parent discarded its child");
            Inspect(root);
            Invalid(()=>ReviewThreads.Check(root with {Replies=new[]{root.Replies[1]}}),"an orphan native reply");
            Invalid(()=>ReviewThreads.Check(root with {Replies=new[]{root.Replies[0],root.Replies[0]}}),"a duplicate reply");
            state.Entries.Add(new(ReviewKind.Comment,4,4,"Other note [Reference](https://example.org/notes?a=1&b=2)","Jo",DateTime.MinValue));
            var sample70=Sample70();
            state.Entries[0]=root with {Picture70=sample70+"."+sample70,Replies=root.Replies.Select((r,i)=>i==0?r with {Picture70=sample70}:r).ToArray()};
            DocxInterop.Save(file,doc);
            using(var package=WordprocessingDocument.Open(file,false))
            {
                var main=package.MainDocumentPart!;
                Check(main.WordprocessingCommentsPart!.HyperlinkRelationships.Any(h=>h.Uri.AbsoluteUri=="https://example.org/notes?a=1&b=2"),"missing web address");
                var validator=new OpenXmlValidator(DocumentFormat.OpenXml.FileFormatVersions.Office2013);
                var errors=validator.Validate(package).Take(3).ToArray();
                Check(errors.Length==0,string.Join(", ",errors.Select(e=>e.Description)));
                XNamespace w="http://schemas.openxmlformats.org/wordprocessingml/2006/main";
                XNamespace w14="http://schemas.microsoft.com/office/word/2010/wordml";
                XNamespace w15="http://schemas.microsoft.com/office/word/2012/wordml";
                var notes=XElement.Parse(main.WordprocessingCommentsPart!.Comments!.OuterXml).Elements(w+"comment").ToArray();
                var extra=XElement.Parse(main.WordprocessingCommentsExPart!.CommentsEx!.OuterXml).Elements(w15+"commentEx").ToArray();
                string Pid(int index)=>(string)notes[index].Elements(w+"p").Last().Attribute(w14+"paraId")!;
                Check(notes.Length==4 && extra.Length==4 && notes.SelectMany(n=>n.Elements(w+"p"))
                    .Select(p=>(string?)p.Attribute(w14+"paraId")).Distinct().Count()==5,"comment identifiers");
                Check((string?)extra[1].Attribute(w15+"paraIdParent")==Pid(0) &&
                    (string?)extra[2].Attribute(w15+"paraIdParent")==Pid(1),"child linked to wrong paragraph");
            }
            var reloaded=ManuscriptReview.For(DocxInterop.Load(file));
            Check(reloaded.Entries.Count==2 && reloaded.Entries.Single(e=>e.Start==4).Text=="Other note [Reference](https://example.org/notes?a=1&b=2)","second comment lost");
            Inspect(reloaded.Entries.Single(e=>e.Start==0));
            var saved70=reloaded.Entries.Single(e=>e.Start==0);
            Check(ReviewPicture70.Pictures(saved70.Picture70).Length==2 && ReviewPicture70.Read(ReviewPicture70.Pictures(saved70.Picture70)[1]).PixelWidth==2 &&
                ReviewPicture70.Read(saved70.Replies[0].Picture70!).PixelHeight==1 &&
                saved70.Replies[1].Picture70==null,"Word picture attachment changed");
            Fixture(file,"00000099");
            Invalid(()=>DocxInterop.Load(file),"a missing Word parent");
            Fixture(file,"0000000C");
            Invalid(()=>DocxInterop.Load(file),"circular Word replies");
        }
        finally{File.Delete(file);}
    }

    static void Fixture(string path,string parent)
    {
        using var package=WordprocessingDocument.Create(path,DocumentFormat.OpenXml.WordprocessingDocumentType.Document);
        var main=package.AddMainDocumentPart();
        main.Document=new W.Document("""
            <w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:body><w:p>
            <w:commentRangeStart w:id="52"/><w:r><w:t>Boat</w:t></w:r><w:commentRangeEnd w:id="52"/>
            <w:r><w:commentReference w:id="52"/></w:r></w:p></w:body></w:document>
            """);
        main.AddNewPart<WordprocessingCommentsPart>().Comments=new W.Comments("""
            <w:comments xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main" xmlns:w14="http://schemas.microsoft.com/office/word/2010/wordml">
            <w:comment w:id="71" w:author="Pat" w:date="2026-12-01T08:20:00Z"><w:p w14:paraId="0000000C"><w:r><w:rPr><w:b/><w:i/><w:strike/><w:color w:val="0070C0"/><w:sz w:val="28"/><w:highlight w:val="yellow"/><w:u w:val="single"/><w:vertAlign w:val="superscript"/></w:rPr><w:t>Agreed</w:t></w:r></w:p></w:comment>
            <w:comment w:id="52" w:author="Alex"><w:p w14:paraId="0000000A"><w:r><w:t>Name?</w:t></w:r></w:p></w:comment>
            <w:comment w:id="8" w:author="Jo"><w:p w14:paraId="00000001"><w:r><w:t>Boat</w:t></w:r></w:p>
            <w:p w14:paraId="0000000B"><w:r><w:t>Tern</w:t></w:r></w:p></w:comment>
            </w:comments>
            """);
        main.AddNewPart<WordprocessingCommentsExPart>().CommentsEx=new W15.CommentsEx($"""
            <w15:commentsEx xmlns:w15="http://schemas.microsoft.com/office/word/2012/wordml">
            <w15:commentEx w15:paraId="0000000A" w15:done="1"/>
            <w15:commentEx w15:paraId="0000000C" w15:paraIdParent="0000000B"/>
            <w15:commentEx w15:paraId="0000000B" w15:paraIdParent="{parent}"/>
            </w15:commentsEx>
            """);
    }
}

public partial class MainWindow
{
    void VerifyThreadUI()
    {
        var author=reviewAuthor;
        void Click(Button b)
        {
            RequireReliability(b.IsEnabled && b.IsVisible,"Unavailable comment control: "+b.Content);
            b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            PumpInput();
        }
        void Enter(Button button,string value)
        {
            // Drive the real modal reply editor on its nested dispatcher.
            var timer=new DispatcherTimer(DispatcherPriority.Background,Dispatcher){Interval=TimeSpan.FromMilliseconds(30)};
            bool saved=false;
            timer.Tick+=(_,_)=>
            {
                var dialog=OwnedWindows.OfType<Window>().FirstOrDefault(w=>w.IsVisible &&
                    (w.Title.StartsWith("Reply to ",StringComparison.Ordinal) || w.Title=="Edit reply"));
                if(dialog==null)return;
                timer.Stop();
                if(dialog.Content is DockPanel panel && panel.Children.OfType<RichTextBox>().FirstOrDefault() is {} box &&
                   panel.Children.OfType<StackPanel>().SelectMany(p=>p.Children.OfType<Button>()).FirstOrDefault() is {} save)
                {
                    box.Document.Blocks.Clear();
                    box.Document.Blocks.Add(new Paragraph(new Run(value){FontWeight=FontWeights.Bold}));
                    save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    saved=dialog.DialogResult==true;
                }
                if(!saved)dialog.Close();
            };
            timer.Start();
            try{Click(button);}finally{timer.Stop();}
            RequireReliability(saved,"The reply editor failed to save a message.");
        }
        try
        {
            if(marks!=null)CloseReview();
            Editor.Document=new FlowDocument(new Paragraph(new Run("The launch sailed.")));
            var note=new ReviewEntry(ReviewKind.Comment,4,10,"Which vessel?","Alex",DateTime.UtcNow);
            ReviewData.Entries.Add(note with {Picture70=ReviewThreadsSelfTest.Sample70()+"."+ReviewThreadsSelfTest.Sample70()});
            ResetReview();ShowReview();PumpInput();
            reviewAuthor="Jo";
            Enter(replyNote!,"Tern");
            Enter(editNote!,"The Tern");
            reviewAuthor="Pat";
            Enter(replyNote!,"Confirmed.");
            var root=ReviewData.Entries.Single();
            RequireReliability(marks!.Items.Count==1 && threadMessages!.Items.Count==3 && root.Replies.Length==2 &&
                root.Replies[0].NoteStyle=="11111111" && root.Replies[0].Text=="The Tern" && root.Replies[0].Author=="Jo" &&
                root.Replies[1].ParentId==root.Replies[0].Id && root.Replies[1].Author=="Pat",
                "Reply, edit or nested reply lost its place.");
            Click(resolveNote!);
            RequireReliability(ReviewData.Entries.Single().Resolved && !replyNote!.IsEnabled,"Resolving a thread left replies active.");
            Editor.Undo();PumpInput();
            RequireReliability(!ReviewData.Entries.Single().Resolved && replyNote!.IsEnabled,"Resolve undo failed.");
            Editor.Redo();PumpInput();
            RequireReliability(ReviewData.Entries.Single().Resolved,"Resolve redo failed.");
            Click(resolveNote!);
            RequireReliability(!ReviewData.Entries.Single().Resolved,"Reopen failed.");
            CaptureReliabilityWindow(this,"CtrlZed60Threads.png");
            CloseReview();
            using var native=new MemoryStream();
            WriteCzdArchive(native);native.Position=0;
            var package=ReadCzdArchive(native);
            Editor.Document=package.Document;ApplyRecoveredSettings(package.Settings!);ResetReview();
            RequireReliability(ReviewData.Entries.Single().Picture70==root.Picture70 && ReviewData.Entries.Single().Replies.SequenceEqual(root.Replies) &&
                new ManuscriptMap(Editor.Document).Text=="The launch sailed.","Native thread data or manuscript changed.");
        }
        finally
        {
            if(marks!=null)CloseReview();
            reviewAuthor=author;
        }
    }
}
