using System;
namespace IPLLegends.Rules
{
    public enum MatchCommentaryLanguage { HindiEnglish, Hindi, English }

    [Serializable]
    public struct MatchCommentaryContext
    {
        public string strikerName, bowlerName;
        public int runs, wickets, legalBalls, totalOvers, target;
        public bool inningsComplete;
        public string completionReason;
        public int BallsRemaining => Math.Max(0, totalOvers * 6 - legalBalls);
    }

    public sealed class MatchCommentaryLine
    {
        public string Hindi { get; }
        public string English { get; }
        public string HindiEnglish { get; }
        public MatchCommentaryLine(string hindi, string english, string mixed)
        { Hindi = hindi ?? ""; English = english ?? ""; HindiEnglish = mixed ?? ""; }
        public string For(MatchCommentaryLanguage language)
        {
            switch (language)
            {
                case MatchCommentaryLanguage.Hindi: return Hindi;
                case MatchCommentaryLanguage.English: return English;
                default: return HindiEnglish;
            }
        }
    }

    /// <summary>Original, deterministic broadcast-style lines driven by adjudicated outcomes.</summary>
    public static class MatchCommentaryEngine
    {
        public static MatchCommentaryLine Build(DeliveryOutcome outcome, MatchCommentaryContext context)
        {
            if (outcome == null) throw new ArgumentNullException(nameof(outcome));
            string batter = SafeName(context.strikerName, "बल्लेबाज़", "the batter");
            string bowler = SafeName(context.bowlerName, "गेंदबाज़", "the bowler");

            if (outcome.isWicket) return Wicket(outcome, batter, bowler, context);
            if (outcome.extraType == ExtraType.Wide)
                return Line("वाइड! एक अतिरिक्त रन मिलेगा और गेंद दोबारा डाली जाएगी।",
                    "Wide called! An extra run, and the delivery will be bowled again.",
                    "Wide! एक extra run और गेंद फिर से डाली जाएगी।");
            if (outcome.extraType == ExtraType.NoBall)
                return Line("नो-बॉल! गेंदबाज़ की गलती, बल्लेबाज़ी टीम को अतिरिक्त रन।",
                    "No-ball! A costly error from the bowler and an extra run for the batting side.",
                    "No-ball! " + bowler + " से गलती—batting side को extra run मिलेगा।");
            if (outcome.extraType == ExtraType.Bye || outcome.extraType == ExtraType.LegBye)
            {
                bool bye = outcome.extraType == ExtraType.Bye;
                return Line(bye ? "बाई के रन—टीम के स्कोर में जुड़ेंगे।" : "लेग-बाई के रन—टीम के स्कोर में जुड़ेंगे।",
                    bye ? "Runs as byes. They go to the team total, not the batter." : "Runs as leg byes. They go to the team total, not the batter.",
                    bye ? "Byes के रन—team total में जुड़ेंगे।" : "Leg-byes के रन—team total में जुड़ेंगे।");
            }
            if (outcome.batterRuns >= 6)
            {
                if (context.target > 0 && context.runs >= context.target)
                    return Line("और इसी के साथ जीत! क्या शानदार छक्का—मुकाबला समाप्त!",
                        "That's the winning hit! A magnificent six finishes the chase!",
                        "और ये winning six! शानदार छक्का और मुकाबला खत्म!");
                return Line("गेंद हवा में… बहुत ऊँची… और सीमा रेखा के पार! छक्का!",
                    "Up, up and away! That has sailed over the boundary for SIX!",
                    "गेंद हवा में… और सीधा stands में! What a SIX!");
            }
            if (outcome.batterRuns == 4)
            {
                if (context.target > 0 && context.runs >= context.target)
                    return Line("गैप मिला और चौका! लक्ष्य हासिल—मैच खत्म!",
                        "Finds the gap for four! Target achieved—the chase is over!",
                        "Gap मिला, FOUR! Target achieved—match finished!");
                return Line("शानदार टाइमिंग! गेंद फील्डरों के बीच से निकली—चार रन!",
                    "Beautiful timing! It races through the gap for FOUR!",
                    "क्या timing है! Gap से निकली गेंद—FOUR!");
            }
            if (outcome.batterRuns == 0)
            {
                if (context.target > 0 && context.BallsRemaining <= 6 && context.runs < context.target)
                    return Line("डॉट बॉल! अब दबाव और बढ़ गया है।",
                        "A dot ball! The pressure is mounting in this chase.",
                        "Dot ball! Chase में pressure बढ़ रहा है!");
                return Line("कोई रन नहीं। " + bowler + " ने अच्छी लाइन और लेंथ से रोका।",
                    "No run. " + bowler + " keeps it tight with a disciplined line and length.",
                    "कोई रन नहीं! " + bowler + " की tight line और length—कोई मौका नहीं।");
            }
            if (outcome.batterRuns == 1)
                return Line("एक रन लेकर स्ट्राइक बदली। समझदारी भरा क्रिकेट।",
                    "They take a single and rotate the strike. Sensible cricket.",
                    "Single लिया, strike rotate की—smart cricket.");
            if (outcome.batterRuns == 2)
                return Line("दो रन पूरे! दोनों बल्लेबाज़ों के बीच शानदार तालमेल।",
                    "They come back for two. Excellent running between the wickets.",
                    "दो रन पूरे! शानदार running between the wickets.");
            return Line("तीन रन दौड़कर पूरे किए—फील्डिंग पर अच्छा दबाव।",
                "They run three. Excellent awareness and running.",
                "तीन रन पूरे! तेज़ दौड़ और बढ़िया awareness.");
        }

        private static MatchCommentaryLine Wicket(DeliveryOutcome outcome, string batter, string bowler,
            MatchCommentaryContext context)
        {
            string hi = DismissalHindi(outcome.wicketKind), en = DismissalEnglish(outcome.wicketKind);
            if (context.inningsComplete)
                return Line("विकेट के साथ पारी समाप्त! " + hi + " " + bowler + " की टीम के लिए बड़ा पल।",
                    "The innings ends with a wicket! " + en + " A huge moment for " + bowler + "'s side.",
                    "Wicket के साथ innings खत्म! " + en + " " + bowler + " की टीम को बड़ा breakthrough!");
            return Line("आउट! " + batter + " की पारी समाप्त। " + hi + " " + bowler + " ने अहम विकेट दिलाया!",
                "OUT! " + batter + hasToWalk() + " " + en + " " + bowler + " delivers a crucial breakthrough!",
                "OUT! " + batter + " की पारी खत्म। " + en + " " + bowler + " gets the breakthrough!");
        }
        private static string hasToWalk() => " has to walk back.";
        private static MatchCommentaryLine Line(string hi, string en, string mixed) => new MatchCommentaryLine(hi,en,mixed);
        private static string SafeName(string value, string hi, string en) => string.IsNullOrWhiteSpace(value) ? hi + " / " + en : value.Trim();
        private static string DismissalHindi(WicketKind kind)
        {
            switch (kind) {
                case WicketKind.Bowled: return "बोल्ड!";
                case WicketKind.Caught: return "कैच आउट!";
                case WicketKind.LBW: return "एलबीडब्ल्यू!";
                case WicketKind.RunOut: return "रन आउट!";
                case WicketKind.Stumped: return "स्टंप आउट!";
                case WicketKind.HitWicket: return "हिट विकेट!";
                case WicketKind.ObstructingField: return "फील्डिंग में बाधा!";
                case WicketKind.HitBallTwice: return "गेंद दो बार खेली!";
                default: return "विकेट गिरा!";
            }
        }
        private static string DismissalEnglish(WicketKind kind)
        {
            switch (kind) {
                case WicketKind.Bowled: return "Clean bowled!";
                case WicketKind.Caught: return "Caught!";
                case WicketKind.LBW: return "LBW!";
                case WicketKind.RunOut: return "Run out!";
                case WicketKind.Stumped: return "Stumped!";
                case WicketKind.HitWicket: return "Hit wicket!";
                case WicketKind.ObstructingField: return "Obstructing the field!";
                case WicketKind.HitBallTwice: return "Hit the ball twice!";
                default: return "A wicket falls!";
            }
        }
    }
}