using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SpookyStreet.Core.Localization;
using Keys = SpookyStreet.Core.Localization.LocalizationKeys.Lantern;

namespace SpookyStreet.Tests.Core
{
    /// <summary>
    /// Case 01 "The Lantern on Pip's Porch" strings (docs/case01-lantern.md, build plan WP3): every key in both tables with
    /// the same context, the child makes the deductions (no line says who, how or why before the child does), lines
    /// stay short for young readers (narrative bible §5), and Pip is a girl (D30).
    /// </summary>
    public class LanternStringsTests
    {
        private static StringTable English => StringTable.Parse(LocalizationTests.BundledEnglishJson());

        private static StringTable Portuguese => StringTable.Parse(
            File.ReadAllText(Path.Combine(Path.GetDirectoryName(LocalizationTests.BundledEnglishPath()), "pt-BR.json")));

        private static List<string> Words(string text) =>
            Regex.Matches(text.ToLowerInvariant(), @"[\p{L}']+").Cast<Match>().Select(m => m.Value).ToList();

        private static string Text(StringTable table, string key)
        {
            Assert.IsTrue(table.TryGet(key, out string text), table.Locale + " is missing " + key);
            return text;
        }

        [Test]
        public void EveryKeyIsInBothTablesWithTheSameContext()
        {
            var english = English;
            var portuguese = Portuguese;
            Assert.AreEqual(Keys.All.Length, Keys.All.Distinct().Count(), "no key twice");
            CollectionAssert.IsSubsetOf(Keys.All, LocalizationKeys.All);
            foreach (string key in Keys.All)
            {
                Assert.IsTrue(english.TryGetEntry(key, out var en), "en.json is missing " + key);
                Assert.IsTrue(portuguese.TryGetEntry(key, out var pt), "pt-BR.json is missing " + key);
                Assert.IsNotEmpty(en.Context, key + " needs translator context");
                Assert.AreEqual(en.Context, pt.Context, key + ": the translator context is English's");
            }
        }

        /// <summary>Notes, tags, looks, hints, musings and captions are perceptions only (D26, bible §5 and §6 item 6).</summary>
        [Test]
        public void PerceptionLinesStateNoConclusion()
        {
            var english = new[]
            {
                "because", "that's why", "that is why", "the answer", "solved", "it was", "so she", "so he", "must be",
                "came through", "came round", "got in", "june", "girl", "boy",
            };
            var portuguese = new[]
            {
                "porque", "por isso", "a resposta", "resolvid", "foi ela", "foi a", "deve ser", "com certeza", "veio por",
                "veio pelo", "june", "menina", "menino",
            };
            foreach (string key in Keys.Perception)
            {
                foreach (string phrase in english)
                {
                    StringAssert.DoesNotContain(phrase, Text(English, key).ToLowerInvariant(), key + ": perception only");
                }

                foreach (string phrase in portuguese)
                {
                    StringAssert.DoesNotContain(phrase, Text(Portuguese, key).ToLowerInvariant(), key + ": perception only");
                }
            }
        }

        /// <summary>Hints point to places; they never name who, the hat, the prints or the star (D26 §6).</summary>
        [Test]
        public void HintsNameAPlaceNeverAClueOrAPerson()
        {
            var hints = Keys.Perception.Where(k => k.StartsWith("c01.hint.")).ToList();
            Assert.AreEqual(16, hints.Count);
            var clueWords = new HashSet<string>
            {
                "june", "she", "her", "hat", "star", "print", "prints", "glitter", "scrap", "girl",
                "ela", "chapéu", "estrela", "pegada", "pegadas", "purpurina", "menina",
            };
            foreach (string key in hints)
            {
                foreach (var table in new[] { English, Portuguese })
                {
                    foreach (string word in Words(Text(table, key)))
                    {
                        Assert.IsFalse(clueWords.Contains(word), $"{table.Locale} {key}: a hint names a place, never '{word}'");
                    }
                }
            }
        }

        /// <summary>Nobody names June, or says the giver was a girl, before the child's own answer (§5, §6).</summary>
        [Test]
        public void NoQuestionOrTestimonyGivesTheGiverAway()
        {
            var beforeReveal = new[]
            {
                Keys.QuestionWho, Keys.QuestionWay, Keys.ValeWatch, Keys.ValeRepeat, Keys.NanaHat, Keys.NanaRepeat,
                Keys.BeaDarkPorch, Keys.BeaLantern, Keys.JuneShy, Keys.KitAsk,
                Keys.OpeningWalkPast, Keys.OpeningCarryIn, Keys.OpeningLantern,
            };
            foreach (string key in beforeReveal)
            {
                var en = Words(Text(English, key));
                foreach (string word in new[] { "june", "she", "her", "girl", "boy" })
                {
                    CollectionAssert.DoesNotContain(en, word, key + ": nothing says who before the child does");
                }

                var pt = Words(Text(Portuguese, key));
                foreach (string word in new[] { "june", "ela", "menina", "menino" })
                {
                    CollectionAssert.DoesNotContain(pt, word, key + ": nothing says who before the child does");
                }
            }

            // The answer to "who" shows the girl the child found, not her name: the reveal introduces June.
            StringAssert.DoesNotContain("june", Text(English, Keys.AnswerWho).ToLowerInvariant());
            StringAssert.DoesNotContain("june", Text(Portuguese, Keys.AnswerWho).ToLowerInvariant());
        }

        /// <summary>The opening shows the question, never a clue to find (bible §5: never ahead of the child).</summary>
        [Test]
        public void TheOpeningAndTheLaterScenesStayInTheirPlace()
        {
            foreach (string key in new[] { Keys.OpeningWalkPast, Keys.OpeningCarryIn, Keys.OpeningLantern })
            {
                foreach (string clue in new[] { "knock", "silver", "owl", "flash", "hat", "window", "gate", "print" })
                {
                    StringAssert.DoesNotContain(clue, Text(English, key).ToLowerInvariant(), key + ": nothing to find in the opening");
                }
            }

            foreach (string key in Keys.AfterSolving)
            {
                foreach (string ahead in new[] { "because", "it was", "who ", "why", "player", "missing", "lost" })
                {
                    StringAssert.DoesNotContain(ahead, Text(English, key).ToLowerInvariant(), key + ": shows, never explains");
                }
            }
        }

        /// <summary>Young readers: 14 words at most per line and about 8 on average (bible §5).</summary>
        [Test]
        public void LinesAreShortForYoungReaders()
        {
            var lines = Keys.All.Where(k => !k.StartsWith("ui.")).ToList();
            foreach (var table in new[] { English, Portuguese })
            {
                var counts = lines.Select(k => (Key: k, Count: Words(Text(table, k)).Count)).ToList();
                foreach (var (key, count) in counts)
                {
                    Assert.LessOrEqual(count, 14, $"{table.Locale} {key}: at most 14 words");
                }

                double spoken = Keys.Spoken.Average(k => Words(Text(table, k)).Count);
                Assert.LessOrEqual(spoken, 9.0, table.Locale + ": testimonies average about 8 words");
                Assert.LessOrEqual(counts.Average(c => c.Count), 8.0, table.Locale + ": the case's lines average 8 words at most");
            }
        }

        /// <summary>D30: lines that address or describe Pip use the feminine in Portuguese.</summary>
        [Test]
        public void PipIsAGirlInPortuguese()
        {
            var pt = Portuguese;
            StringAssert.Contains("querida", Text(pt, Keys.ValeWatch));
            StringAssert.Contains("Bem-vinda", Text(pt, Keys.JuneWelcome));
            StringAssert.Contains("a menina nova", Text(pt, Keys.JuneWelcome));
            StringAssert.Contains("Uma detetive", Text(pt, Keys.KitBadge));
            Assert.AreEqual("Novata", Text(pt, Keys.BadgeNewKid));
            Assert.AreEqual("Detetive Júnior", Text(pt, Keys.BadgeJuniorDetective));
            foreach (string key in Keys.Spoken.Concat(new[] { Keys.BadgeNewKid, Keys.BadgeJuniorDetective }))
            {
                StringAssert.Contains("a girl", English.TryGetEntry(key, out var entry) ? entry.Context : "",
                    key + ": the context says Pip is a girl");
            }
        }

        /// <summary>The owner's names: Rua das Lanternas, Tia Kit, Sr. Vale, Vovó Pearl; Candlebrook and first names stay.</summary>
        [Test]
        public void NamesFollowTheOwnersDecision()
        {
            var pt = Portuguese;
            StringAssert.Contains("Rua das Lanternas", Text(pt, Keys.ContinueNewMystery));
            StringAssert.Contains("Rua das Lanternas", Text(pt, Keys.KitBadge));
            StringAssert.Contains("Tia Kit", Text(pt, Keys.EndingBooth));
            StringAssert.Contains("Sr. Vale", Text(pt, Keys.NoteValeWatch));
            StringAssert.Contains("Vovó Pearl", Text(pt, Keys.NoteNanaHat));
            StringAssert.Contains("Pip", Text(pt, Keys.CaseName));
            foreach (string key in Keys.All)
            {
                string text = Text(pt, key);
                foreach (string english in new[] { "Lantern Lane", "Aunt Kit", "Mr. Vale", "Nana Pearl" })
                {
                    StringAssert.DoesNotContain(english, text, key);
                }
            }
        }
    }
}
