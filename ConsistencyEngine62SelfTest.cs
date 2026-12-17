namespace CtrlZed;

internal static class ConsistencyEngine62SelfTest
{
    internal static void Verify()
    {
        static void Check(bool condition,string hint)
        {
            if(!condition)throw new InvalidOperationException("Consistency review — "+hint);
        }
        var text=new[]{
            "⚓ The organisation sets a long-term plan for Beatrice at CtrlZed.",
            "An organization asked Beatrce about the long term and Ctrlzed.",
            "We used 1kg in the UK on 3 March 2026.",
            "We bought 2.50 kg from the U.K. on 2026-03-04.",
            "https://example.org/organization organization@example.org {organization} 04/05/2026",
            "The copper bell began ringing. Slowly, slowly, slowly, slowly.",
            "On the quay the copper bell began ringing."
        };
        var results=ConsistencyEngine62.Scan(text,Array.Empty<string>(),CancellationToken.None);
        var categories=new[]{"Spelling","Names","Capitalisation","Hyphenation","Units","Abbreviations","Dates","Repeated words","Repeated phrases"};
        foreach(string category in categories)
            Check(results.Any(g=>g.Category==category),"missing "+category);
        Check(results.Select(g=>g.Key).Distinct().Count()==results.Count,"duplicate preference identifier");
        foreach(var group in results)
        foreach(var hit in group.Hits)
        {
            Check(text[hit.Paragraph].Substring(hit.Start,hit.Length)==hit.Text,"incorrect original-text offset");
            if(!group.CanReplace)
                Check(ConsistencyEngine62.Replacement(group,hit,"other")==null,"unsafe change offered");
        }
        var spelling=results.Single(g=>g.Category=="Spelling");
        Check(spelling.Hits.Count==2 && spelling.Hits[0].Text=="organisation","address or field code included");
        var unit=results.Single(g=>g.Category=="Units");
        Check(ConsistencyEngine62.Replacement(unit,unit.Hits[1],"1kg")=="2.50kg" &&
            ConsistencyEngine62.Replacement(unit,unit.Hits[0],"20 kilograms")=="1 kilogram" &&
            ConsistencyEngine62.Replacement(unit,unit.Hits[0],"20 g")==null,"unsafe unit conversion");
        Check(results.Single(g=>g.Category=="Dates").Hits.Count==3,"missing or misread date");
        var abbreviation=results.Single(g=>g.Category=="Abbreviations");
        Check(ConsistencyEngine62.Replacement(abbreviation,abbreviation.Hits.Last(),"UK")=="UK",
            "abbreviation punctuation");
        var saved=new Dictionary<string,string>();
        foreach(var group in results.Where(g=>g.CanReplace))
            saved[group.Key]=group.Hits.First().Text;
        var later=ConsistencyEngine62.Scan(new[]{"Organization, Beatrce, Ctrlzed, long term, 2 kg and U.K."},
            Array.Empty<string>(),CancellationToken.None,saved);
        foreach(var group in results.Where(g=>g.CanReplace))
            Check(later.Any(g=>g.Key==group.Key && g.Suggested==saved[group.Key]),"lost preference for "+group.Key);
        var caps=later.First(g=>g.Key==spelling.Key);
        Check(ConsistencyEngine62.Replacement(caps,caps.Hits[0],"organisation")=="Organisation","sentence case lost");
        var recognised=ConsistencyEngine62.Scan(new[]{"Ask Beatrce first."},new[]{"Beatrice"},CancellationToken.None);
        Check(recognised.Any(g=>g.Category=="Names" && g.Suggested=="Beatrice"),"dictionary name missed");
        var exceptions=ConsistencyEngine62.Scan(new[]{"Beatrice and Beatrce."},new[]{"Beatrice","Beatrce"},CancellationToken.None);
        Check(!exceptions.Any(g=>g.Category=="Names"),"accepted names conflated");
        var basic=ConsistencyEngine62.Scan(new[]{"Wind and rain. The wind eased. We left on 3 June 2024 and returned on 5 May 2025."},
            Array.Empty<string>(),CancellationToken.None);
        Check(basic.Count==0,"ordinary initial capitals or dates flagged");
        try
        {
            ConsistencyEngine62.Scan(text,Array.Empty<string>(),new CancellationToken(true));
            throw new InvalidOperationException("A cancelled scan completed.");
        }
        catch(OperationCanceledException){ }
    }
}
