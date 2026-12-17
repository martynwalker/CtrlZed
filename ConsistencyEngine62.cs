using System.Globalization;
using System.Text.RegularExpressions;

namespace CtrlZed;

// Offsets refer to the original UTF-16 paragraph. No WPF objects enter the scanner.
internal sealed record ConsistencyHit62(int Paragraph,int Start,int Length,string Text)
{
    internal bool KeepStop {get;init;}
    internal bool NextStop {get;init;}
}

internal sealed record ConsistencyGroup62(string Key,string Category,string Title,string Explanation,
    bool CanReplace,IReadOnlyList<ConsistencyHit62> Hits)
{
    public string? Suggested {get;init;}
}

internal static class ConsistencyEngine62
{
    // Pairs are explicit: sweeping -ise/-ize rules would also "correct" words
    // such as size, and a mechanical -our rule would change unrelated words.
    static readonly Dictionary<string,string> Spellings=MakeSpellings();
    static Dictionary<string,string> MakeSpellings()
    {
        var map=new Dictionary<string,string>(StringComparer.Ordinal);
        void Add(string first,string second,params string[] suffixes)
        {
            foreach(string suffix in suffixes)map[first+suffix]=map[second+suffix]=first+suffix;
        }
        foreach(string root in "armour behaviour colour favour flavour harbour honour humour labour neighbour odour rumour saviour tumour vapour".Split(' '))
            Add(root,root.Replace("our","or"),"","s");
        foreach(string root in "colour favour flavour harbour honour humour labour neighbour".Split(' '))
            Add(root,root.Replace("our","or"),"ed","ing");
        foreach(string root in "centre theatre litre kilometre centimetre millimetre fibre sabre calibre".Split(' '))
            Add(root,root[..^2]+"er","","s");
        foreach(string root in "organis recognis realis criticis civilis customis prioritis optimis authoris modernis visualis capitalis categoris finalis mobilis normalis standardis specialis summaris apologis emphasis utilis analys".Split(' '))
            Add(root,root[..^1]+"z","e","es","ed","ing");
        foreach(string root in "organis realis civilis customis authoris modernis visualis capitalis categoris mobilis normalis standardis specialis optimis".Split(' '))
            Add(root,root[..^1]+"z","ation","ations");
        foreach(string pair in "defence/defense offence/offense pretence/pretense catalogue/catalog dialogue/dialog analogue/analog aeroplane/airplane grey/gray judgement/judgment travelling/traveling travelled/traveled traveller/traveler cancelled/canceled cancelling/canceling modelling/modeling modelled/modeled ageing/aging fulfil/fulfill centrepiece/centerpiece encyclopaedia/encyclopedia manoeuvre/maneuver jewellery/jewelry favourite/favorite neighbourly/neighborly neighbourhood/neighborhood colourful/colorful organisation/organization".Split(' '))
        {
            var split=pair.Split('/');
            Add(split[0],split[1],"","s");
        }
        return map;
    }

    static readonly HashSet<string> Stop=new((
        "a about above across after again all also am an and any are around as at back be because been before being below between both but by can cannot could day did do does doing down during each either else even every few first for from further get go going good had has have he her here hers herself him himself his how i if in into is it its itself just last like made make many may me might more most much must my near never new next no nor not now of off on once one only or other our out over perhaps quite rather said same say see she should since so some still such than that the their them then there these they this those through time to too two under until up us very want was we well were what when where whether which while who whom why will with without would you your "+
        "january february march april june july august september october november december monday tuesday wednesday thursday friday saturday sunday chapter part section table figure page").Split(' '),StringComparer.Ordinal);
    static readonly HashSet<string> Compounds=new(
        "e-mail co-operate co-operation co-ordinate co-ordination well-being long-term short-term decision-making re-enter re-entry on-line off-line web-site".Split(' '),
        StringComparer.Ordinal);

    const string Month=@"(?i:Jan(?:uary)?|Feb(?:ruary)?|Mar(?:ch)?|Apr(?:il)?|May|Jun(?:e)?|Jul(?:y)?|Aug(?:ust)?|Sep(?:t(?:ember)?)?|Oct(?:ober)?|Nov(?:ember)?|Dec(?:ember)?)";
    const string Space=@"[ \u00a0\u202f]";
    const string Day=@"[0-9]{1,2}(?:st|nd|rd|th)?";
    const string DatePattern=@"(?:[0-9]{4}-[0-9]{2}-[0-9]{2}|[0-9]{1,2}[/.-][0-9]{1,2}[/.-][0-9]{4}|"+
        Day+Space+"+"+Month+@"\.?"+Space+@"+[0-9]{4}|"+Month+@"\.?"+Space+"+"+Day+",?"+Space+@"+[0-9]{4})";
    const string UnitPattern=@"(?<number>[0-9]+(?:[.,][0-9]+)*)(?<gap>"+Space+@"*)(?<unit>kilograms?|milligrams?|grams?|millimet(?:er|re)s?|centimet(?:er|re)s?|kilomet(?:er|re)s?|met(?:er|re)s?|millilit(?:er|re)s?|lit(?:er|re)s?|hours?|minutes?|seconds?|tonnes?|inches|inch|feet|foot|miles?|pounds?|ounces?|kg|mg|g|mm|cm|km/h|km|m|ml|mL|l|L|mph|ft|lb|oz|mi|h|min|s|°C|°F|%|kW|MW|W|kWh|MHz|kHz|Hz|MB|GB|TB|KB|V|mA|A|mm²|cm²|m²|mm³|cm³|m³)";
    const string Boundary=@"(?![\p{L}\p{M}\p{N}_])";
    const string Dotted=@"(?:[A-Z]\.){1,9}[A-Z]\.?";
    static readonly Regex Tokens=new(
        @"(?<![\p{L}\p{M}\p{N}_])(?:(?<skip>(?i:https?://|www\.)\S+|[\w.+%-]{1,120}@\S+|\{[^{}\r\n]{1,512}\}|(?:[\w-]+\.)+(?i:com|net|org|co\.uk|uk|io|edu|gov)(?:/\S*)?"+Boundary+@")|"+
        "(?<date>"+DatePattern+")"+Boundary+"|(?<measurement>"+UnitPattern+")"+Boundary+
        @"|(?<dotted>"+Dotted+")"+Boundary+@"|(?<word>\p{L}[\p{L}\p{M}]*(?:[-‐‑'’]\p{L}[\p{L}\p{M}]*)*)"+Boundary+")",
        RegexOptions.CultureInvariant|RegexOptions.Compiled,TimeSpan.FromSeconds(3));
    static readonly Regex UnitForm=new(@"\A"+UnitPattern+@"\z",RegexOptions.CultureInvariant,TimeSpan.FromSeconds(1));
    static readonly Regex Initials=new(@"\A(?:[A-Z]{2,10}|"+Dotted+@")\z",RegexOptions.CultureInvariant);
    static readonly Regex CompoundWord=new(@"\A\p{L}+(?:[ ‐‑-]\p{L}+)*\z",RegexOptions.CultureInvariant);
    static string Fold(string text)=>text.ToLowerInvariant().Replace('‐','-').Replace('‑','-');
    static string Closed(string text)=>Fold(text).Replace("-","").Replace(" ","");
    static string Bare(string text)=>text.Replace(".","");
    static bool IsName(string value)=>value.Length is >=5 and <=32 && char.IsUpper(value[0]) &&
        value.Skip(1).Any(char.IsLower) && value.All(char.IsLetter) && !Stop.Contains(Fold(value));
    static string? DateStyle(string value)
    {
        // Numeric dates are classified by their written separators only. Both
        // orders are possible, so this check never infers a replacement date.
        if(char.IsLetter(value[0]))return "month first";
        if(value.Any(char.IsLetter))return "day first";
        var parts=value.Split('/','-','.');
        if(parts.Length!=3)return null;
        var numbers=parts.Select(x=>int.Parse(x,CultureInfo.InvariantCulture)).ToArray();
        if(parts[0].Length==4)
            return DateOnly.TryParseExact(value,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out _)?"year first":null;
        int year=numbers[2];
        bool Valid(int day,int month)=>year>0 && month is >0 and <=12 && day>=1 && day<=DateTime.DaysInMonth(year,month);
        return Valid(numbers[0],numbers[1])||Valid(numbers[1],numbers[0])?"numeric "+value[parts[0].Length]:null;
    }

    static string UnitName(string unit)
    {
        if(unit is "feet" or "foot")return "foot";
        if(unit=="inches")return "inch";
        return unit.Length>3 && unit.EndsWith('s')?unit[..^1]:unit;
    }
    static string UnitKey(string form)=>UnitName(form) switch
    {
        "millimetre" or "millimeter"=>"mm","centimetre" or "centimeter"=>"cm",
        "metre" or "meter"=>"m","kilometre" or "kilometer"=>"km",
        "millilitre" or "milliliter" or "mL"=>"ml","litre" or "liter" or "L"=>"l",
        "gram"=>"g","kilogram"=>"kg","milligram"=>"mg","foot"=>"ft",
        "mile"=>"mi","pound"=>"lb","ounce"=>"oz","hour"=>"h","minute"=>"min","second"=>"s",
        var u=>u
    };
    static string UnitStyle(Match match)=>
        (match.Groups["gap"].Length==0?"":" ")+UnitName(match.Groups["unit"].Value);

    static string UnitReplacement(Match source,Match model)
    {
        string amount=source.Groups["number"].Value;
        string unit=UnitName(model.Groups["unit"].Value);
        string gap=model.Groups["gap"].Value;
        if(unit.Length>=4 && char.IsLower(unit[0]) && unit!="km/h")
        {
            bool one=decimal.TryParse(amount,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var n) && n==1;
            if(!one)unit=unit switch{"foot"=>"feet","inch"=>"inches",_=>unit+"s"};
        }
        return amount+gap+unit;
    }

    static string WithCase(string source,string chosen)
    {
        if(source.All(c=>!char.IsLetter(c)||char.IsUpper(c)))return chosen.ToUpperInvariant();
        var lower=chosen.ToLowerInvariant();
        return char.IsUpper(source[0])?char.ToUpperInvariant(lower[0])+lower[1..]:lower;
    }

    // A persisted preference may originate in an imported document. Verify
    // that it belongs to this family before exposing it as a replacement.
    internal static string? Replacement(ConsistencyGroup62 group,ConsistencyHit62 hit,string chosenVariant)
    {
        if(!group.CanReplace || string.IsNullOrWhiteSpace(chosenVariant) || chosenVariant.Length>256 || hit.Text.Length==0)return null;
        string original=hit.Text;
        switch(group.Category)
        {
            case "Spelling":
                return Spellings.TryGetValue(Fold(original),out string? key) &&
                    Spellings.TryGetValue(Fold(chosenVariant),out string? other) && key==other?WithCase(original,chosenVariant):null;
            case "Capitalisation":
                return string.Equals(original,chosenVariant,StringComparison.OrdinalIgnoreCase)?chosenVariant:null;
            case "Hyphenation":
                return CompoundWord.IsMatch(chosenVariant) && Closed(original)==Closed(chosenVariant)?WithCase(original,chosenVariant):null;
            case "Names":
                return IsName(chosenVariant) && (chosenVariant==original || Near(original,chosenVariant))?chosenVariant:null;
            case "Abbreviations":
                if(!Initials.IsMatch(chosenVariant) || Bare(original)!=Bare(chosenVariant))return null;
                if(hit.KeepStop && !chosenVariant.EndsWith('.'))return chosenVariant+".";
                if(hit.NextStop && chosenVariant.EndsWith('.'))return chosenVariant[..^1];
                return chosenVariant;
            case "Units":
                var before=UnitForm.Match(original);
                var model=UnitForm.Match(chosenVariant);
                if(!before.Success || !model.Success || UnitKey(before.Groups["unit"].Value)!=UnitKey(model.Groups["unit"].Value))return null;
                return UnitReplacement(before,model);
            default:return null;
        }
    }

    // Deletion signatures avoid an all-pairs name comparison. A matching
    // signature must still pass a one-edit check, including a transposition.
    static IEnumerable<string> Signatures(string name)
    {
        yield return name;
        for(int i=1;i<name.Length;i++)yield return name.Remove(i,1);
    }

    static bool Near(string a,string b)
    {
        a=Fold(a);b=Fold(b);
        if(a==b || a[0]!=b[0] || Math.Abs(a.Length-b.Length)>1)return false;
        if(a.Length>b.Length)(a,b)=(b,a);
        int i=1;
        while(i<a.Length && a[i]==b[i])i++;
        if(a.Length!=b.Length)return a.AsSpan(i).SequenceEqual(b.AsSpan(i+1));
        if(a.AsSpan(i+1).SequenceEqual(b.AsSpan(i+1)))return true;
        return i+1<a.Length && a[i]==b[i+1] && a[i+1]==b[i] && a.AsSpan(i+2).SequenceEqual(b.AsSpan(i+2));
    }

    sealed class Bucket
    {
        internal readonly List<ConsistencyHit62> Hits=new();
        internal readonly HashSet<string> Styles=new(StringComparer.Ordinal);
        internal bool DistinctiveCase;
        internal void Add(ConsistencyHit62 hit,string style)
        {
            Hits.Add(hit);Styles.Add(style);
        }
    }

    readonly record struct Word(ConsistencyHit62 Hit,string Lower,int Chain);
    readonly record struct Phrase(string A,string B,string? C,string? D);

    internal static IReadOnlyList<ConsistencyGroup62> Scan(IReadOnlyList<string> paragraphs,
        IReadOnlyCollection<string> words,CancellationToken token,IReadOnlyDictionary<string,string>? preferred=null)
    {
        token.ThrowIfCancellationRequested();
        var result=new List<ConsistencyGroup62>();
        var approved=words.Where(s=>!string.IsNullOrWhiteSpace(s) && s.Length<=128).ToHashSet(StringComparer.Ordinal);
        var preferredWords=approved.GroupBy(Fold).Where(g=>g.Count()==1).ToDictionary(g=>g.Key,g=>g.Single());
        var dates=new Bucket();
        var units=new Dictionary<string,Bucket>();
        var abbreviations=new Dictionary<string,Bucket>();
        var compounds=new Dictionary<string,Bucket>();
        var hyphenated=new HashSet<string>(Compounds.Select(Closed));
        var tokens=new List<Word>();
        var byWord=new Dictionary<string,Bucket>();
        var spellings=new Dictionary<string,Bucket>();
        var names=new Dictionary<string,Bucket>();
        var accounted=new HashSet<string>();
        static Bucket Get(Dictionary<string,Bucket> dictionary,string key)
        {
            if(!dictionary.TryGetValue(key,out var bucket))dictionary[key]=bucket=new Bucket();
            return bucket;
        }
        string? Saved(string category,string key)=>
            preferred!=null && preferred.TryGetValue(category+" · "+key,out var value)?value:null;

        void Add(string category,string key,string title,string reason,Bucket bucket,bool replace=true,string? canonical=null)
        {
            token.ThrowIfCancellationRequested();
            if(bucket.Hits.Count==0)return;
            var group=new ConsistencyGroup62(category+" · "+key,category,title,reason,replace,bucket.Hits);
            string? suggestion=replace?Saved(category,key)??canonical:null;
            if(suggestion!=null && Replacement(group,bucket.Hits[0],suggestion)==null)suggestion=null;
            if(suggestion!=null)
            {
                if(bucket.Hits.All(h=>Replacement(group,h,suggestion)==h.Text))return;
            }
            else if(bucket.Styles.Count<2 || (replace && bucket.Hits.All(h=>approved.Contains(h.Text))))return;
            result.Add(group with {Suggested=suggestion});
        }

        if(preferred!=null)
            foreach(string key in preferred.Keys)
                if(key.StartsWith("Hyphenation · ",StringComparison.Ordinal))
                    hyphenated.Add(key["Hyphenation · ".Length..]);

        for(int p=0;p<paragraphs.Count;p++)
        {
            token.ThrowIfCancellationRequested();
            string text=paragraphs[p];
            int previous=-1,chain=0;
            foreach(Match match in Tokens.Matches(text))
            {
                token.ThrowIfCancellationRequested();
                if(match.Length>128 || match.Groups["skip"].Success)continue;
                int start=match.Index,end=start+match.Length;
                var value=match.Value;
                var hit=new ConsistencyHit62(p,start,value.Length,value);
                if(match.Groups["date"].Success)
                {
                    if(DateStyle(value) is string style)dates.Add(hit,style);
                    continue;
                }
                if(match.Groups["measurement"].Success)
                {
                    Get(units,UnitKey(match.Groups["unit"].Value)).Add(hit,UnitStyle(match));
                    continue;
                }
                if(Initials.IsMatch(value))
                {
                    int after=end;
                    while(after<text.Length && char.IsWhiteSpace(text[after]))after++;
                    var abbr=hit with
                    {
                        KeepStop=value.EndsWith('.') && (after==text.Length || char.IsUpper(text[after])),
                        NextStop=end<text.Length && text[end]=='.'
                    };
                    Get(abbreviations,Bare(value)).Add(abbr,value);
                }

                if(!match.Groups["word"].Success)continue;
                string lower=Fold(value);
                bool attached=previous>=0 && start>previous && text.AsSpan(previous,start-previous).Trim(' ').IsEmpty;
                chain=attached?chain+1:1;
                previous=end;
                tokens.Add(new Word(hit,lower,chain));
                if(lower.Contains('-') && CompoundWord.IsMatch(value))hyphenated.Add(Closed(value));
                var bucket=Get(byWord,lower);
                bucket.Add(hit,value);
                if(value.Any(char.IsUpper))
                {
                    int j=start-1;
                    while(j>=0 && (char.IsWhiteSpace(text[j]) || "‘“'\"(".Contains(text[j])))j--;
                    if(value.Skip(1).Any(char.IsUpper) || (j>=0 && !".!?".Contains(text[j])))
                        bucket.DistinctiveCase=true;
                }
                if(Spellings.TryGetValue(lower,out var spelling))Get(spellings,spelling).Add(hit,lower);
                if(IsName(value))Get(names,value).Add(hit,value);
            }
        }

        var spellingPreferences=approved.Where(w=>Spellings.ContainsKey(Fold(w))).GroupBy(w=>Spellings[Fold(w)])
            .Where(g=>g.Count()==1).ToDictionary(g=>g.Key,g=>g.Single());
        foreach(var pair in spellings)
        {
            string? canonical=spellingPreferences.GetValueOrDefault(pair.Key);
            int n=result.Count;
            Add("Spelling",pair.Key,pair.Key,"These spellings vary. Choose a form to use throughout, or keep an exception.",pair.Value,true,canonical);
            if(result.Count!=n)accounted.UnionWith(pair.Value.Styles);
        }

        for(int i=0;i<tokens.Count;i++)
        {
            if((i&255)==0)token.ThrowIfCancellationRequested();
            var word=tokens[i];
            var closed=Closed(word.Lower);
            if(hyphenated.Contains(closed))Get(compounds,closed).Add(word.Hit,word.Lower);
            if(word.Chain<2)continue;
            var left=tokens[i-1].Hit;
            string joined=tokens[i-1].Lower+word.Lower;
            int length=word.Hit.Start+word.Hit.Length-left.Start;
            if(!hyphenated.Contains(joined) || length>128 || !CompoundWord.IsMatch(joined))continue;
            string text=paragraphs[left.Paragraph].Substring(left.Start,length);
            if(!CompoundWord.IsMatch(text))continue;
            Get(compounds,joined).Add(new ConsistencyHit62(left.Paragraph,left.Start,length,text),Fold(text));
        }
        foreach(var pair in compounds)
        {
            var sample=pair.Value.Hits.FirstOrDefault(h=>h.Text.Contains('-'))??pair.Value.Hits.First();
            Add("Hyphenation",pair.Key,sample.Text,"Check whether the words belong together, separately or with a hyphen in each context.",pair.Value);
        }

        foreach(var pair in abbreviations)
            Add("Abbreviations",pair.Key,pair.Key,"Choose whether to use full stops between these initials.",pair.Value);
        foreach(var pair in byWord)
        {
            token.ThrowIfCancellationRequested();
            if(accounted.Contains(pair.Key) || Stop.Contains(pair.Key))continue;
            string? canonical=preferredWords.GetValueOrDefault(pair.Key);
            if(!pair.Value.DistinctiveCase && canonical==null && Saved("Capitalisation",pair.Key)==null)continue;
            if(canonical!=null && !pair.Value.DistinctiveCase && char.IsLower(canonical[0]))canonical=null;
            Add("Capitalisation",pair.Key,canonical??pair.Value.Hits[0].Text,
                "Check the capital letters, particularly at the start of a sentence and in proper names.",pair.Value,true,canonical);
        }
        Add("Dates","date styles","Date formats","Compare the date formats in context. Edit dates in the document to avoid changing their meaning.",dates,false);
        foreach(var pair in units)
            Add("Units",pair.Key,pair.Key+" measurements",
                "Choose an example for its spacing and unit style. Each quantity stays unchanged.",pair.Value);

        var lookup=new Dictionary<string,List<string>>();
        var savedNames=(preferred??new Dictionary<string,string>()).Where(p=>p.Key.StartsWith("Names · ",StringComparison.Ordinal))
            .Select(p=>p.Value).Where(s=>!string.IsNullOrEmpty(s) && IsName(s));
        foreach(var name in approved.Where(IsName).Concat(savedNames).Concat(names.Keys).Distinct().OrderBy(x=>x,StringComparer.Ordinal))
        {
            token.ThrowIfCancellationRequested();
            if(accounted.Contains(Fold(name)) || spellings.ContainsKey(Spellings.GetValueOrDefault(Fold(name))??"") ||
                byWord.TryGetValue(Fold(name),out var same) && same.Styles.Count>1)continue;
            var candidates=new HashSet<string>();
            foreach(var signature in Signatures(Fold(name)).Distinct())
            {
                if(!lookup.TryGetValue(signature,out var list))lookup[signature]=list=new List<string>();
                candidates.UnionWith(list);
                if(list.Count<32)list.Add(name);
            }
            foreach(string other in candidates)
            {
                if(!Near(name,other) || (approved.Contains(name) && approved.Contains(other)))continue;
                string? canonical=approved.Contains(name)?name:approved.Contains(other)?other:null;
                var bucket=new Bucket();
                foreach(var variant in new[]{other,name})
                    if(names.TryGetValue(variant,out var present))
                        foreach(var hit in present.Hits)bucket.Add(hit,variant);
                if(bucket.Hits.Count==0)continue;
                // Avoid treating consecutive ordinary sentence-openers as close names.
                if(canonical==null && bucket.Styles.Count==2 && bucket.Hits.Count==2 &&
                   !byWord[Fold(name)].DistinctiveCase && !byWord[Fold(other)].DistinctiveCase &&
                   Math.Min(name.Length,other.Length)<7)continue;
                bucket.Hits.Sort((a,b)=>a.Paragraph==b.Paragraph?a.Start.CompareTo(b.Start):a.Paragraph.CompareTo(b.Paragraph));
                Add("Names",other+" / "+name,other+" or "+name,
                    canonical==null?"These names are one edit apart. They may refer to different people.":
                    "The document dictionary contains ‘"+canonical+"’. Check whether this is the same name.",bucket,true,canonical);
            }
        }

        AddRepetition(tokens,paragraphs,byWord,preferredWords.Keys.ToHashSet(),result,token);
        return result;
    }

    static void AddRepetition(List<Word> words,IReadOnlyList<string> paragraphs,Dictionary<string,Bucket> byWord,
        HashSet<string> dictionary,List<ConsistencyGroup62> result,CancellationToken token)
    {
        // Compare the longest phrases first. A phrase wholly contained in a
        // repeated longer passage does not earn several shorter warnings.
        var covered=new bool[words.Count];
        var coveredWords=new Dictionary<string,int>();
        const string note="Review the wording in context. Repetition may be deliberate.";
        int phrases=0;
        for(int length=4;length>=2 && phrases<32;length--)
        {
            var first=new Dictionary<Phrase,int>();
            var repeated=new Dictionary<Phrase,List<int>>();
            for(int i=0;i<=words.Count-length;i++)
            {
                if((i&255)==0)token.ThrowIfCancellationRequested();
                int last=i+length-1;
                if(words[last].Chain<length || covered[i] && covered[last] ||
                    words[last].Hit.Start+words[last].Hit.Length-words[i].Hit.Start>160)continue;
                int content=0;
                for(int j=i;j<=last;j++)
                    if(words[j].Lower.Length>=3 && !Stop.Contains(words[j].Lower) && !dictionary.Contains(words[j].Lower))content++;
                if(content<2)continue;
                var phrase=new Phrase(words[i].Lower,words[i+1].Lower,length>=3?words[i+2].Lower:null,length==4?words[i+3].Lower:null);
                if(first.TryAdd(phrase,i))continue;
                if(!repeated.TryGetValue(phrase,out var starts))repeated[phrase]=starts=new List<int>{first[phrase]};
                if(i>=starts[^1]+length)starts.Add(i);
            }
            foreach(var item in repeated.Values.Where(v=>v.Count>=(length==4?2:3)).OrderByDescending(v=>v.Count))
            {
                token.ThrowIfCancellationRequested();
                if(phrases>=32)break;
                if(item.All(i=>covered[i] || covered[i+length-1]))continue;
                var hits=new List<ConsistencyHit62>();
                foreach(int start in item)
                {
                    var from=words[start].Hit;
                    var to=words[start+length-1].Hit;
                    string text=paragraphs[from.Paragraph].Substring(from.Start,to.Start+to.Length-from.Start);
                    hits.Add(new ConsistencyHit62(from.Paragraph,from.Start,text.Length,text));
                    for(int j=start;j<start+length;j++)
                    {
                        if(covered[j])continue;
                        covered[j]=true;
                        coveredWords[words[j].Lower]=coveredWords.GetValueOrDefault(words[j].Lower)+1;
                    }
                }
                var title=Fold(hits[0].Text);
                result.Add(new ConsistencyGroup62("Repeated phrases · "+title,"Repeated phrases",title,note,false,hits));
                phrases++;
            }
        }

        int minimum=Math.Max(4,words.Count/500);
        foreach(var pair in byWord.Where(p=>p.Key.Length>=4 && p.Value.Hits.Count>=minimum &&
            p.Value.Hits.Count>coveredWords.GetValueOrDefault(p.Key) && !Stop.Contains(p.Key) && !dictionary.Contains(p.Key) &&
            p.Value.Hits.Any(h=>char.IsLower(h.Text[0]))).OrderByDescending(p=>p.Value.Hits.Count).Take(32))
        {
            token.ThrowIfCancellationRequested();
            result.Add(new ConsistencyGroup62("Repeated words · "+pair.Key,"Repeated words",pair.Key,note,false,pair.Value.Hits));
        }
    }
}
