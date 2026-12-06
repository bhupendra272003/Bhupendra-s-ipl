using System;
using System.Collections.Generic;

namespace IPLLegends.Franchise
{
    public enum StadiumRoofStyle { Open, PartialCanopy, FullRingCanopy, DistinctiveCanopy }
    public enum StadiumArchitectureStyle { HistoricUrbanOval, CompactUrbanBowl, LargeModernBowl, ClassicGrandOval, ModernCanopyBowl, MountainScenicBowl, ModernRegionalBowl }

    [Serializable]
    public sealed class StadiumRecord
    {
        public string stadiumId;
        public string stadiumName;
        public string city;
        public string franchiseId;
        public bool isPrimaryHomeGround;
        public StadiumRoofStyle roofStyle;
        public StadiumArchitectureStyle architecture;
        public string seatingPalette;
        public string visualNotes;
        public string referenceUrl;
    }

    [Serializable]
    public sealed class SeasonHomeVenueAssignment
    {
        public int season;
        public string franchiseId;
        public string stadiumId;
        public int scheduledHomeMatches;
    }

    /// <summary>Offline catalogue of IPL home and alternate venues. Visual notes guide original procedural art.</summary>
    public static class IPLStadiumCatalog
    {
        private static readonly List<StadiumRecord> Grounds = new List<StadiumRecord>
        {
            Ground("chepauk","M. A. Chidambaram Stadium","Chennai","CSK",true,StadiumRoofStyle.PartialCanopy,StadiumArchitectureStyle.HistoricUrbanOval,"Mustard yellow, navy, concrete","Historic urban oval; yellow seating tiers, selective white roof canopies and compact city surroundings.","https://www.iplt20.com/venues"),
            Ground("arun-jaitley","Arun Jaitley Stadium","Delhi","DC",true,StadiumRoofStyle.PartialCanopy,StadiumArchitectureStyle.CompactUrbanBowl,"Blue, navy, mixed accent seats","Compact urban ground with close stands, blue seating sections and city-side pavilion geometry.","https://www.iplt20.com/venues"),
            Ground("narendra-modi","Narendra Modi Stadium","Ahmedabad","GT",true,StadiumRoofStyle.FullRingCanopy,StadiumArchitectureStyle.LargeModernBowl,"Orange, yellow, navy","Very large circular bowl, strong orange seating identity, continuous roof ring and wide concourses.","https://www.iplt20.com/venues"),
            Ground("eden-gardens","Eden Gardens","Kolkata","KKR",true,StadiumRoofStyle.PartialCanopy,StadiumArchitectureStyle.ClassicGrandOval,"Pale blue, green, concrete","Historic grand oval, broad tiered stands, pavilion and prominent floodlight towers; crowd scale is a major visual feature.","https://www.iplt20.com/venues"),
            Ground("ekana","BRSABV Ekana Cricket Stadium","Lucknow","LSG",true,StadiumRoofStyle.DistinctiveCanopy,StadiumArchitectureStyle.ModernCanopyBowl,"Red, blue, white, teal","Modern oval bowl with distinctive white-and-green roof panels and contrasting red/blue seating.","https://www.iplt20.com/venues"),
            Ground("wankhede","Wankhede Stadium","Mumbai","MI",true,StadiumRoofStyle.PartialCanopy,StadiumArchitectureStyle.CompactUrbanBowl,"Blue, white, concrete","Compact coastal-city bowl; open sightlines, tiered stands, pavilion ends and strong night-match atmosphere.","https://www.mumbaiindians.com/stadium"),
            Ground("mullanpur","Maharaja Yadavindra Singh International Cricket Stadium","New Chandigarh / Mullanpur","PBKS",true,StadiumRoofStyle.PartialCanopy,StadiumArchitectureStyle.ModernRegionalBowl,"Red, navy, pale grey","Modern oval stadium with red/navy seating, open concourses and contemporary pavilion blocks.","https://www.iplt20.com/venues"),
            Ground("sawai-mansingh","Sawai Mansingh Stadium","Jaipur","RR",true,StadiumRoofStyle.PartialCanopy,StadiumArchitectureStyle.HistoricUrbanOval,"Pink, blue, cream","Jaipur identity with pink-toned accents, historic pavilion character and open seating bowl; avoid inventing palace replicas.","https://www.iplt20.com/venues"),
            Ground("chinnaswamy","M. Chinnaswamy Stadium","Bengaluru","RCB",true,StadiumRoofStyle.PartialCanopy,StadiumArchitectureStyle.CompactUrbanBowl,"Red, black, dark grey","Compact city-centre stadium, vivid red/black crowd identity, roof canopy and intense floodlit atmosphere.","https://www.iplt20.com/venues"),
            Ground("rajiv-gandhi","Rajiv Gandhi International Cricket Stadium","Hyderabad","SRH",true,StadiumRoofStyle.PartialCanopy,StadiumArchitectureStyle.ModernRegionalBowl,"Blue, white, orange","Large modern oval, blue/white seating blocks, broad outfield and floodlight towers.","https://www.iplt20.com/venues"),
            Ground("barsapara","Dr. Bhupen Hazarika Cricket Stadium (Barsapara)","Guwahati","RR",false,StadiumRoofStyle.DistinctiveCanopy,StadiumArchitectureStyle.ModernCanopyBowl,"Green, yellow, blue, white","Multi-tier seating with white canopy roof and green/yellow/blue seat sections; tropical Northeast setting.","https://www.rajasthanroyals.com/latest-news/assam-cricket-association-aca-stadium-cricket-barsapara-t20-records-stats"),
            Ground("hpca-dharamshala","Himachal Pradesh Cricket Association Stadium","Dharamshala","PBKS",false,StadiumRoofStyle.PartialCanopy,StadiumArchitectureStyle.MountainScenicBowl,"Red, green, yellow, blue","Scenic mountain backdrop, colourful stands and open sightlines; mountain skyline is part of the venue identity.","https://www.indiatoday.in/sports/ipl-2023/story/ipl-pbks-vs-dc-dharamsala-beautiful-cricket-ground-shikhar-dhawan-2380522-2023-05-17"),
            Ground("raipur","Shaheed Veer Narayan Singh International Cricket Stadium","Raipur","RCB",false,StadiumRoofStyle.PartialCanopy,StadiumArchitectureStyle.ModernRegionalBowl,"Blue, teal, orange","Large modern oval bowl, blue/teal seating with orange accent blocks and broad exterior concourses.","https://www.haribhoomi.com/state-local/chhattisgarh/odi-match-raipur-tickets-available-starting-today-656147")
        };

        private static readonly List<SeasonHomeVenueAssignment> Season2026 = new List<SeasonHomeVenueAssignment>
        {
            Assignment("CSK","chepauk",7), Assignment("DC","arun-jaitley",7), Assignment("GT","narendra-modi",7),
            Assignment("KKR","eden-gardens",7), Assignment("LSG","ekana",7), Assignment("MI","wankhede",7),
            Assignment("PBKS","mullanpur",4), Assignment("PBKS","hpca-dharamshala",3),
            Assignment("RR","sawai-mansingh",4), Assignment("RR","barsapara",3),
            Assignment("RCB","chinnaswamy",5), Assignment("RCB","raipur",2),
            Assignment("SRH","rajiv-gandhi",7)
        };

        public static IReadOnlyList<StadiumRecord> All => Grounds;
        public static IReadOnlyList<SeasonHomeVenueAssignment> GetSeasonAssignments(int season)
        {
            if (season == 2026) return Season2026;
            return new List<SeasonHomeVenueAssignment>();
        }
        public static StadiumRecord GetById(string stadiumId)
        {
            foreach (var ground in Grounds)
                if (string.Equals(ground.stadiumId, stadiumId, StringComparison.OrdinalIgnoreCase)) return ground;
            return null;
        }
        public static List<StadiumRecord> GetFranchiseGrounds(string franchiseId, bool includeAlternates = true)
        {
            var result = new List<StadiumRecord>();
            foreach (var ground in Grounds)
                if (ground.franchiseId == franchiseId && (includeAlternates || ground.isPrimaryHomeGround)) result.Add(ground);
            return result;
        }
        private static StadiumRecord Ground(string id, string name, string city, string franchise, bool primary,
            StadiumRoofStyle roof, StadiumArchitectureStyle architecture, string palette, string notes, string source)
        {
            return new StadiumRecord { stadiumId=id, stadiumName=name, city=city, franchiseId=franchise,
                isPrimaryHomeGround=primary, roofStyle=roof, architecture=architecture,
                seatingPalette=palette, visualNotes=notes, referenceUrl=source };
        }
        private static SeasonHomeVenueAssignment Assignment(string team, string ground, int matches) =>
            new SeasonHomeVenueAssignment { season=2026, franchiseId=team, stadiumId=ground, scheduledHomeMatches=matches };
    }
}
