using System;
using System.Collections.Generic;
using SpookyStreet.Core.Season;

namespace SpookyStreet.Core.Parent
{
    /// <summary>A tool line on the grown-ups' page: its name and how many of its finds the child has made.</summary>
    public sealed class SeasonParentTool
    {
        internal SeasonParentTool(string id, string nameKey, int found, int total)
        {
            Id = id;
            NameKey = nameKey;
            Found = found;
            Total = total;
        }

        public string Id { get; }

        public string NameKey { get; }

        public int Found { get; }

        public int Total { get; }
    }

    /// <summary>
    /// The season's lines for the "For grown-ups" page (behind the parent gate, S004 §2.5): the only place where the
    /// season is counted (D38 keeps numbers away from the child). Computed on the device from the same inputs as
    /// <see cref="SeasonView"/>; nothing is stored and nothing leaves the device.
    /// </summary>
    public sealed class SeasonParentLines
    {
        private SeasonParentLines(int nightsSolved, IReadOnlyList<SeasonParentTool> tools, IReadOnlyList<string> placeKeys)
        {
            NightsSolved = nightsSolved;
            Tools = tools;
            PlaceKeys = placeKeys;
        }

        /// <summary>The heading over the tool lines ("Detective tools").</summary>
        public string ToolsHeadingKey => SeasonKeyNames.ParentTools;

        /// <summary>The line that carries a tool's finds ("{found} of {total} little finds").</summary>
        public string FindsLineKey => SeasonKeyNames.ParentLensFinds;

        public int NightsSolved { get; }

        /// <summary>Tools the child owns, in story order, with their finds counted.</summary>
        public IReadOnlyList<SeasonParentTool> Tools { get; }

        /// <summary>The names of the places that opened, in story order.</summary>
        public IReadOnlyList<string> PlaceKeys { get; }

        public static SeasonParentLines From(SeasonTable table, SeasonInputs inputs)
        {
            table = table ?? throw new ArgumentNullException(nameof(table));
            var view = SeasonProgress.Derive(table, inputs);
            int nights = 0;
            var tools = new List<SeasonParentTool>();
            var places = new List<string>();
            foreach (var night in table.Nights)
            {
                var spread = view.Spread(night.CaseId);
                if (spread == null || spread.Tonight)
                {
                    continue;
                }

                nights++;
                if (night.Place != null)
                {
                    places.Add(night.Place.ParentKey);
                }

                if (night.Tool != null && view.Owns(night.Tool.Id))
                {
                    int found = 0;
                    foreach (var spot in night.Tool.Spots)
                    {
                        if (view.Found(spot.Id))
                        {
                            found++;
                        }
                    }

                    tools.Add(new SeasonParentTool(night.Tool.Id, night.Tool.ParentKey, found, night.Tool.Spots.Count));
                }
            }

            return new SeasonParentLines(nights, tools, places);
        }
    }
}
