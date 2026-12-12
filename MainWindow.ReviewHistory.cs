using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace CtrlZed;

public partial class MainWindow
{
    // Text edits are coalesced by WPF. Match the character styles as well as
    // the text so that consecutive formatting edits have distinct undo states.
    sealed record ReviewFrame(string Text,ReviewSpan[] Styles,ManuscriptReview State);
    readonly List<ReviewFrame> reviewUndo=new(),reviewRedo=new();
    ReviewSpan[] reviewStyles=Array.Empty<ReviewSpan>();
    ManuscriptReview? pendingReview;

    void RememberReview(List<ReviewFrame> history,string text,ReviewSpan[] styles)
    {
        history.Add(new(text,styles,ReviewData.Copy()));
        while(history.Count>128 || (history.Count>1 &&
            history.Sum(x=>(long)x.Text.Length+32L*x.Styles.Length+4L*x.State.Entries.Count)>4000000))
            history.RemoveAt(0);
    }

    void RefreshReviewSnapshot()
    {
        var map=ReviewData.Active?new ManuscriptMap(Editor.Document):null;
        reviewText=map?.Text;
        reviewStyles=map==null?Array.Empty<ReviewSpan>():ReviewFormatting.Capture(Editor.Document,map);
    }

    // WPF records local rendering-property changes in the rich text editor's
    // native undo unit. Set two temporary values in order and clear the property
    // before returning. Replay visits the values backwards on Undo and forwards
    // on Redo. No text, tag, hidden character or permanent property is inserted.
    sealed class ReviewCheckpoint(MainWindow owner,ManuscriptReview state)
    {
        public ManuscriptReview State=state;
        public void Replay()
        {
            if(!owner.reviewing)owner.pendingReview=State;
        }
    }
    static readonly DependencyProperty ReviewCheckpointProperty=DependencyProperty.RegisterAttached(
        "ReviewCheckpointValue",typeof(ReviewCheckpoint),typeof(MainWindow),
        new FrameworkPropertyMetadata(null,FrameworkPropertyMetadataOptions.AffectsRender,
            (_,e)=>{if(e.NewValue is ReviewCheckpoint checkpoint)checkpoint.Replay();}));

    void CommitReviewEdit(Action edit,string status)
    {
        if(Editor.IsReadOnly || reviewing)return;
        var doc=Editor.Document;
        var saved=ReviewData.Copy();
        var before=new ReviewCheckpoint(this,saved);
        var after=new ReviewCheckpoint(this,saved);
        bool complete=false,marked=false;
        reviewing=true;
        Editor.BeginChange();
        try
        {
            var block=doc.Blocks.FirstBlock??new Paragraph();
            if(block.Parent==null)doc.Blocks.Add(block);
            block.SetValue(ReviewCheckpointProperty,before);
            block.SetValue(ReviewCheckpointProperty,after);
            block.ClearValue(ReviewCheckpointProperty);
            marked=true;
            edit();
            ReviewData.Check(new ManuscriptMap(doc).Text);
            after.State=ReviewData.Copy();
            reviewRedo.Clear();
            complete=true;
        }
        finally
        {
            try
            {
                Editor.EndChange();
                if(!complete)
                {
                    if(marked && Editor.CanUndo)Editor.Undo();
                    ManuscriptReview.Set(doc,saved);
                }
            }
            finally
            {
                reviewing=false;
                pendingReview=null;
                RefreshReviewSnapshot();
                DisplayReview();
                MarkDirty(complete?status:"Review interrupted. Check the manuscript.");
            }
        }
    }

    void TrackEdit(TextChangedEventArgs e)
    {
        if(reviewing || suppressDirty || !ReferenceEquals(reviewedDocument,Editor.Document) ||
           !ReferenceEquals(e.OriginalSource,Editor))return;
        if(pendingReview is {} replay)
        {
            pendingReview=null;
            ResetReviewMoves();
            var state=replay.Copy();
            state.Tracking=ReviewData.Tracking;
            ManuscriptReview.Set(Editor.Document,state);
            RefreshReviewSnapshot();
            DisplayReview();
            return;
        }
        if(!ReviewData.Active && reviewText==null)return;
        var map=new ManuscriptMap(Editor.Document);
        string? old=reviewText;
        var oldStyles=reviewStyles;
        reviewText=map.Text;
        reviewStyles=ReviewFormatting.Capture(Editor.Document,map);
        if(old==null || old==map.Text && oldStyles.SequenceEqual(reviewStyles))return;
        bool undo=e.UndoAction==UndoAction.Undo,redo=e.UndoAction==UndoAction.Redo;
        if(undo || redo)ResetReviewMoves();
        var history=undo?reviewUndo:reviewRedo;
        int match=undo || redo?history.FindLastIndex(x=>x.Text==map.Text && x.Styles.SequenceEqual(reviewStyles)):-1;
        if(match>=0)
        {
            RememberReview(undo?reviewRedo:reviewUndo,old,oldStyles);
            var state=history[match].State;
            state.Tracking=ReviewData.Tracking;
            ManuscriptReview.Set(Editor.Document,state);
            history.RemoveRange(match,history.Count-match);
        }
        else
        {
            RememberReview(reviewUndo,old,oldStyles);
            reviewRedo.Clear();
            if(old==map.Text)ReviewFormatting.Track(ReviewData,old,oldStyles,reviewStyles,Reviewer);
            else if(!ReviewData.Tracking || undo || redo || !TryTrackReviewMove(old,map.Text,oldStyles))
            {
                var change=e.Changes.OrderBy(x=>x.Offset).FirstOrDefault();
                var anchor=change==null?null:Editor.Document.ContentStart.GetPositionAtOffset(change.Offset);
                ReviewData.Edit(old,map.Text,anchor==null?int.MaxValue:map.Offset(anchor),Reviewer,ReviewData.Tracking,oldStyles);
            }
        }
        DisplayReview();
    }
}
