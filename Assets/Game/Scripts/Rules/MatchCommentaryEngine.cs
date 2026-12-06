using System;
using System.Collections.Generic;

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

        // Before/after figures used for real milestone detection.
        public int previousTeamRuns, previousBatterRuns;
        public int batterRuns, batterBalls;
        public int previousPartnershipRuns, partnershipRuns, partnershipBalls;
        public bool partnershipEnded;
        public int endedPartnershipRuns, endedPartnershipBalls;

        // Accumulated figures for the current over.
        public bool overCompleted;
        public int overRuns, overWickets, overLegalBalls;

        public int BallsRemaining => Math.Max(0, totalOvers * 6 - legalBalls);
        public int RunsRequired => target > 0 ? Math.Max(0, target - runs) : 0;
        public float RequiredRunRate => target <= runs || BallsRemaining == 0
            ? 0f : RunsRequired * 6f / BallsRemaining;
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

    /// <summary>Original, deterministic broadcast-style commentary driven by match facts.</summary>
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
            if (outcome.IsNoBall)
            {
                if (outcome.extraType == ExtraType.Bye || outcome.extraType == ExtraType.LegBye)
                {
                    bool bye = outcome.extraType == ExtraType.Bye;
                    return Line(bye ? "नो-बॉल और बाई के रन! अतिरिक्त रन टीम के खाते में जुड़ेंगे।" : "नो-बॉल और लेग-बाई! अतिरिक्त रन टीम के खाते में जुड़ेंगे।",
                        bye ? "No-ball plus byes. The penalty and bye runs go to the team total." : "No-ball plus leg-byes. The penalty and leg-bye runs go to the team total.",
                        bye ? "No-ball और byes—penalty सहित team total में runs जुड़ेंगे।" : "No-ball और leg-byes—penalty सहित team total में runs जुड़ेंगे।");
                }
                return Line("नो-बॉल! गेंदबाज़ की गलती, बल्लेबाज़ी टीम को अतिरिक्त रन।",
                    "No-ball! A costly error from the bowler and an extra run for the batting side.",
                    "No-ball! " + bowler + " से गलती—batting side को extra run मिलेगा।");
            }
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

        /// <summary>Returns additional milestone/over/chase lines in deterministic broadcast order.</summary>
        public static List<MatchCommentaryLine> BuildMatchEvents(MatchCommentaryContext context)
        {
            var lines = new List<MatchCommentaryLine>();

            if (Crossed(context.previousBatterRuns, context.batterRuns, 100))
                lines.Add(Line("शतक पूरा! क्या शानदार पारी—" + context.strikerName + " ने कमाल कर दिया!",
                    "A CENTURY! What an outstanding innings from " + context.strikerName + "!",
                    "CENTURY! क्या शानदार innings—" + context.strikerName + " brings up 100!"));
            else if (Crossed(context.previousBatterRuns, context.batterRuns, 50))
                lines.Add(Line("अर्धशतक पूरा! दबाव में एक बेहतरीन पारी।",
                    "That's a half-century! A fine knock under pressure.",
                    "FIFTY! शानदार half-century और पारी को मजबूत आधार!"));

            int teamMilestone = NextMilestone(context.previousTeamRuns, context.runs, 50);
            if (teamMilestone > 0)
                lines.Add(Line("टीम के " + teamMilestone + " रन पूरे! स्कोरबोर्ड आगे बढ़ रहा है।",
                    "The team reaches " + teamMilestone + "! Another landmark on the scoreboard.",
                    "Team total " + teamMilestone + " के पार! एक और milestone हासिल!"));

            if (context.partnershipEnded && context.endedPartnershipRuns >= 30)
                lines.Add(Line("यह साझेदारी टूटी। दोनों बल्लेबाज़ों ने " + context.endedPartnershipRuns + " रन जोड़े।",
                    "The partnership is broken after " + context.endedPartnershipRuns + " valuable runs.",
                    "Partnership खत्म! दोनों ने मिलकर " + context.endedPartnershipRuns + " runs जोड़े।"));
            else if (Crossed(context.previousPartnershipRuns, context.partnershipRuns, 50))
                lines.Add(Line("पचास रन की साझेदारी! दोनों बल्लेबाज़ों के बीच शानदार तालमेल।",
                    "A fifty-run partnership! Excellent understanding between the two batters.",
                    "50-run partnership! दोनों के बीच शानदार understanding!"));

            if (context.overCompleted)
                lines.Add(OverSummary(context));

            if (!context.inningsComplete && context.target > 0 && context.BallsRemaining > 0 &&
                context.BallsRemaining <= 12 && context.RunsRequired > 0 &&
                (context.RequiredRunRate >= 12f || context.wickets >= 7))
                lines.Add(Line("अब मुकाबला बेहद रोमांचक! " + context.BallsRemaining + " गेंदों में " +
                    context.RunsRequired + " रन चाहिए।",
                    "This is getting tight! " + context.RunsRequired + " needed from " +
                    context.BallsRemaining + " balls. Required rate: " + context.RequiredRunRate.ToString("0.0") + ".",
                    "Game on! " + context.BallsRemaining + " balls में " + context.RunsRequired +
                    " runs चाहिए—required rate " + context.RequiredRunRate.ToString("0.0") + "!"));

            return lines;
        }

        private static MatchCommentaryLine OverSummary(MatchCommentaryContext context)
        {
            int completedOver = context.legalBalls / 6;
            string wicketWord = context.overWickets == 1 ? "wicket" : "wickets";
            return Line("ओवर समाप्त—" + context.overRuns + " रन, " + context.overWickets +
                " विकेट। अब तक का स्कोर " + context.runs + "/" + context.wickets + "।",
                "End of over " + completedOver + ": " + context.overRuns + " runs and " +
                context.overWickets + " " + wicketWord + ". The score moves to " + context.runs + "/" + context.wickets + ".",
                "Over " + completedOver + " खत्म—" + context.overRuns + " runs, " + context.overWickets +
                " " + wicketWord + ". Score: " + context.runs + "/" + context.wickets + ".");
        }

        private static bool Crossed(int before, int after, int milestone) => before < milestone && after >= milestone;
        private static int NextMilestone(int before, int after, int step)
        {
            if (after <= before || step <= 0) return 0;
            int milestone = (before / step + 1) * step;
            return milestone <= after ? milestone : 0;
        }

        private static MatchCommentaryLine Wicket(DeliveryOutcome outcome, string batter, string bowler,
            MatchCommentaryContext context)
        {
            string hi = DismissalHindi(outcome.wicketKind), en = DismissalEnglish(outcome.wicketKind);
            if (outcome.IsNoBall)
                return Line("नो-बॉल पर विकेट! " + hi + " नियमों के अनुसार बल्लेबाज़ आउट है।",
                    "No-ball, but the dismissal stands: " + en,
                    "No-ball पर भी wicket! " + en + " बल्लेबाज़ आउट है।");
            if (context.inningsComplete)
                return Line("विकेट के साथ पारी समाप्त! " + hi + " " + bowler + " की टीम के लिए बड़ा पल।",
                    "The innings ends with a wicket! " + en + " A huge moment for " + bowler + "'s side.",
                    "Wicket के साथ innings खत्म! " + en + " " + bowler + " की टीम को बड़ा breakthrough!");
            return Line("आउट! " + batter + " की पारी समाप्त। " + hi + " " + bowler + " ने अहम विकेट दिलाया!",
                "OUT! " + batter + " has to walk back. " + en + " " + bowler + " delivers a crucial breakthrough!",
                "OUT! " + batter + " की पारी खत्म। " + en + " " + bowler + " gets the breakthrough!");
        }

        private static MatchCommentaryLine Line(string hi, string en, string mixed) => new MatchCommentaryLine(hi, en, mixed);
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