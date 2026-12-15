using System.Collections.Generic;
using System.Linq;
using BalanceBound.Audio;
using BalanceBound.Core;
using NUnit.Framework;
using UnityEngine;

namespace BalanceBound.Tests
{
    public sealed class MapRosterTests
    {
        [Test]
        public void EveryArenaHasItsOwnTransparentBeamAndRoundSupport()
        {
            var beams = new HashSet<Sprite>();
            var supports = new HashSet<Sprite>();
            for (int map = 0; map < MapCatalog.Count; map++)
            {
                var beam = ArenaSurfaceArt.Beam(map);
                var support = ArenaSurfaceArt.Support(map);
                Assert.That(beams.Add(beam), Is.True, "Reused arena platform " + map);
                Assert.That(supports.Add(support), Is.True, "Reused arena support " + map);
                Assert.That(beam.rect.width / beam.rect.height, Is.GreaterThan(8));
                Assert.That(support.rect.width / support.rect.height, Is.InRange(0.8f, 1.2f));
                Assert.That(beam.pivot.y, Is.InRange(0, beam.rect.height));
                Assert.That(beam.texture.alphaIsTransparency, Is.True);
            }
        }

        [Test]
        public void ElevenCompleteMapsAndRandomCoverTheEntireRoster()
        {
            Assert.That(MapCatalog.All.Length, Is.EqualTo(11));
            Assert.That(MapCatalog.ChoiceCount, Is.EqualTo(12));
            Assert.That(MapCatalog.All.Select(m => m.Key).Distinct().Count(), Is.EqualTo(11));
            Assert.That(MapCatalog.All.Select(m => m.Mechanic).Distinct().Count(), Is.EqualTo(11));
            var draws = new HashSet<int>();
            for (int i = 0; i < MapCatalog.Count; i++)
            {
                Assert.That(MapCatalog.Resolve(i, 12345), Is.EqualTo(i));
                draws.Add(MapCatalog.Resolve(MapCatalog.RandomChoice, i));
                var background = MapCatalog.Background(i);
                Assert.That(background, Is.Not.Null);
                Assert.That(background.texture.width, Is.GreaterThanOrEqualTo(1280));
                Assert.That(background.bounds.size.x / background.bounds.size.y, Is.InRange(1.7f,1.9f));
                Assert.That(MapCatalog.All[i].Warning, Is.Not.Empty);
            }
            Assert.That(draws, Is.EquivalentTo(Enumerable.Range(0,11)));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => MapCatalog.Resolve(12,0));
        }

        [Test]
        public void EveryMapHasAudiblyDifferentSynchronizedOriginalMusic()
        {
            var signatures = new HashSet<long>();
            for (int map = 0; map < MapCatalog.Count; map++)
            {
                var theme = MapScore.Loop(map,0);
                var pcm = new float[theme.samples];
                Assert.That(theme.GetData(pcm,0), Is.True);
                Assert.That(pcm.Any(sample => Mathf.Abs(sample) > 0.05f), Is.True, "Silent theme " + map);
                long signature = 17;
                unchecked { for (int i = 300; i < pcm.Length; i += 997) signature = signature*31 + Mathf.RoundToInt(pcm[i]*100000); }
                Assert.That(signatures.Add(signature), Is.True, "Reused theme " + map);
                for (int layer = 1; layer < 4; layer++)
                {
                    var stem = MapScore.Loop(map,layer);
                    Assert.That(stem.samples, Is.EqualTo(theme.samples), "Unsynchronized stem " + map);
                    Assert.That(stem.frequency, Is.EqualTo(theme.frequency));
                }
            }
        }
    }
}
