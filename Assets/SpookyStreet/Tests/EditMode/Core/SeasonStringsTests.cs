using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SpookyStreet.Core.Localization;
using Keys = SpookyStreet.Core.Localization.LocalizationKeys.Season;

namespace SpookyStreet.Tests.Core
{
    /// <summary>
    /// Progression strings (docs/progression-plan.md P2, D44): every key in both tables with the same context, no number
    /// or count before the child (D38), perceptions that never state a conclusion or point at a case (D26), finds clear
    /// of case 01's clues and of the finale (docs/progression-finds.md), short lines, and Pip is a girl (D30).
    /// </summary>
    public class SeasonStringsTests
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

        private static string Context(string key)
        {
            Assert.IsTrue(English.TryGetEntry(key, out var entry), "en.json is missing " + key);
            return entry.Context;
        }

        [Test]
        public void EveryKeyIsInBothTablesWithTheSameContext()
        {
            var english = English;
            var portuguese = Portuguese;
            Assert.AreEqual(Keys.All.Length, Keys.All.Distinct().Count(), "no key twice");
            CollectionAssert.IsSubsetOf(Keys.All, LocalizationKeys.All);
            CollectionAssert.IsEmpty(Keys.All.Intersect(LocalizationKeys.Lantern.All), "only new keys, none of case 01's");
            foreach (string key in Keys.All)
            {
                Assert.IsTrue(english.TryGetEntry(key, out var en), "en.json is missing " + key);
                Assert.IsTrue(portuguese.TryGetEntry(key, out var pt), "pt-BR.json is missing " + key);
                Assert.IsNotEmpty(en.Context, key + " needs translator context");
                Assert.AreEqual(en.Context, pt.Context, key + ": the translator context is English's");
                Assert.IsFalse(en.IsPlural || pt.IsPlural, key + ": plain lines, no plural forms");
            }

            Assert.AreEqual(8, Keys.LensFinds.Length, "the eight finds of docs/progression-finds.md");
            foreach (string key in Keys.LensFinds)
            {
                Assert.AreEqual(key, Keys.LensFind(key.Substring("lens.find.".Length)), "the key ends with the spot ID");
            }
        }

        /// <summary>D38: no digits, placeholders, number words, ordinals or counting phrases in anything the child sees.</summary>
        [Test]
        public void TheChildSeesNoNumbersOrCounts()
        {
            var english = new HashSet<string>
            {
                "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve",
                "first", "second", "third", "fourth", "fifth", "last", "next", "how", "many", "more", "left", "count",
                "number", "half", "every", "each",
            };
            var portuguese = new HashSet<string>
            {
                "dois", "duas", "três", "quatro", "cinco", "seis", "sete", "oito", "nove", "dez", "onze", "doze",
                "primeiro", "primeira", "segundo", "segunda", "terceiro", "terceira", "quarto", "quinta", "último",
                "última", "próximo", "próxima", "quantos", "quantas", "mais", "faltam", "falta", "conta", "número",
                "metade", "todos", "todas", "cada",
            };
            foreach (string key in Keys.ChildFacing)
            {
                foreach (var table in new[] { English, Portuguese })
                {
                    string text = Text(table, key);
                    Assert.IsFalse(Regex.IsMatch(text, @"[\d{}]"), $"{table.Locale} {key}: no digit or count placeholder: {text}");
                }

                string en = Text(English, key);
                Assert.IsFalse(Regex.IsMatch(en, @"\b(all of|of all|out of|one more|so many|lots of)\b", RegexOptions.IgnoreCase),
                    $"en {key}: no counting phrase: {en}");
                foreach (string word in Words(en))
                {
                    Assert.IsFalse(english.Contains(word), $"en {key}: no number or count word '{word}'");
                }

                foreach (string word in Words(Text(Portuguese, key)))
                {
                    // "quarto" is also "room": allowed only as the room.
                    if (word == "quarto" && Text(English, key).ToLowerInvariant().Contains("room"))
                    {
                        continue;
                    }

                    Assert.IsFalse(portuguese.Contains(word), $"pt-BR {key}: no number or count word '{word}'");
                }
            }

            // Counts live only behind the parent gate.
            StringAssert.Contains("{0}", Text(English, Keys.ParentLensFinds));
            StringAssert.Contains("{1}", Text(Portuguese, Keys.ParentLensFinds));
            foreach (string key in Keys.ParentPage)
            {
                StringAssert.StartsWith("ui.parent.", key);
                StringAssert.Contains("the child (6-9) never sees it", Context(key));
            }
        }

        /// <summary>Finds, the parcel, the room and the album describe what is seen, never why (D26, bible §6 item 6).</summary>
        [Test]
        public void PerceptionLinesStateNoConclusion()
        {
            var english = new[]
            {
                "because", "that's why", "that is why", "the answer", "solved", "it was", "must be", "means", "clue",
                "who ", "why", "secret",
            };
            var portuguese = new[]
            {
                "porque", "por isso", "a resposta", "resolvid", "foi ela", "foi a", "deve ser", "com certeza",
                "significa", "quer dizer", "pista", "quem", "segredo",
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

        /// <summary>
        /// The finds never look or sound like a clue of case 01 (star, silver glitter, pointy prints, the hat, gates,
        /// lanterns, the orange scrap), a later case's motif (moth, fox, moon, bell, kite), or Mr. Vale and his
        /// things (the finale's twist); nor like a person to find (docs/progression-finds.md).
        /// </summary>
        [Test]
        public void FindsStayClearOfCluesAndTheFinale()
        {
            var english = new HashSet<string>
            {
                "star", "stars", "silver", "glitter", "pointy", "print", "prints", "boot", "hat", "gate", "lantern",
                "orange", "scrap", "paper", "mouse", "moth", "fox", "moon", "bell", "kite", "vale", "bench", "watch",
                "june", "girl", "boy", "someone", "who", "pumpkin",
            };
            var portuguese = new HashSet<string>
            {
                "estrela", "estrelinha", "prateada", "prateado", "purpurina", "pontuda", "pontudas", "pegada",
                "pegadas", "bota", "chapéu", "portão", "portãozinho", "lanterna", "laranja", "papel", "rato", "ratinho",
                "mariposa", "raposa", "lua", "sino", "pipa", "vale", "banco", "relógio", "june", "menina", "menino",
                "alguém", "quem", "abóbora",
            };
            foreach (string key in Keys.LensFinds)
            {
                foreach (string word in Words(Text(English, key)))
                {
                    Assert.IsFalse(english.Contains(word), $"en {key}: a find never says '{word}'");
                }

                foreach (string word in Words(Text(Portuguese, key)))
                {
                    Assert.IsFalse(portuguese.Contains(word), $"pt-BR {key}: a find never says '{word}'");
                }

                string context = Context(key).ToLowerInvariant();
                foreach (string thing in new[] { "vale", "bench", "bell", "pumpkin", "gate", "the green", "backyard" })
                {
                    StringAssert.DoesNotContain(thing, context, key + ": not on Vale's things, the case's places or the finale's");
                }
            }
        }

        /// <summary>Young readers: 14 words at most per line and about 8 on average (bible §5).</summary>
        [Test]
        public void LinesAreShortForYoungReaders()
        {
            var lines = Keys.ChildFacing.ToList();
            foreach (var table in new[] { English, Portuguese })
            {
                var counts = lines.Select(k => (Key: k, Count: Words(Text(table, k)).Count)).ToList();
                foreach (var (key, count) in counts)
                {
                    Assert.LessOrEqual(count, 14, $"{table.Locale} {key}: at most 14 words");
                }

                Assert.LessOrEqual(counts.Average(c => c.Count), 8.0, table.Locale + ": the lines average 8 words at most");
                foreach (string key in Keys.BadgeTitles.Concat(new[] { Keys.VerbLookCloser, Keys.AlbumTab }))
                {
                    Assert.LessOrEqual(Words(Text(table, key)).Count, 5, $"{table.Locale} {key}: a label, not a sentence");
                }
            }
        }

        /// <summary>D30 and the plan's titles: Pip is a girl; the badge's pt-BR titles are the owner's (D44).</summary>
        [Test]
        public void PipIsAGirl()
        {
            var pt = Portuguese;
            Assert.AreEqual("Detetive da Rua", Text(pt, Keys.BadgeStreetDetective));
            Assert.AreEqual("Detetive da Rua das Lanternas", Text(pt, Keys.BadgeLaneDetective));
            Assert.AreEqual("Detetive de Candlebrook", Text(pt, Keys.BadgeCandlebrookDetective));
            var aboutPip = Keys.BadgeTitles.Concat(Keys.Perception).Concat(new[]
            {
                Keys.VerbLookCloser, Keys.BeaShowMe, Keys.AlbumTab, Keys.AlbumTitle, Keys.AlbumFinds, Keys.AlbumNotebook,
                Keys.AlbumWatch, Keys.ParentPlaceRoom,
            });
            foreach (string key in aboutPip)
            {
                StringAssert.Contains("a girl", Context(key), key + ": the context says Pip is a girl");
            }

            var masculine = new Regex(@"\b(o detetive|detetive júnior|novato|sozinho|cansado|pronto|bem-vindo|você mesmo|dele)\b",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            foreach (string key in Keys.All)
            {
                Assert.IsFalse(masculine.IsMatch(Text(pt, key)), $"{key}: no masculine form for Pip: {Text(pt, key)}");
            }
        }

        /// <summary>The owner's names: Rua das Lanternas, Tia Kit, Sr. Vale; Candlebrook and first names stay.</summary>
        [Test]
        public void NamesFollowTheOwnersDecision()
        {
            var pt = Portuguese;
            StringAssert.Contains("Rua das Lanternas", Text(pt, Keys.BadgeLaneDetective));
            StringAssert.Contains("Candlebrook", Text(pt, Keys.BadgeCandlebrookDetective));
            StringAssert.Contains("June", Text(pt, Keys.ParcelJuneWave));
            StringAssert.Contains("Pip", Text(pt, Keys.ParentPlaceRoom));
            foreach (string key in Keys.All)
            {
                foreach (string english in new[] { "Lantern Lane", "Aunt Kit", "Mr. Vale", "Nana Pearl", "Lantern Week" })
                {
                    StringAssert.DoesNotContain(english, Text(pt, key), key);
                }
            }
        }
    }
}
