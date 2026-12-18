using HuyenLo.Probes;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.Network;
using HuyenLo.Probes.UI;
using NUnit.Framework;
using UnityEngine;

namespace HuyenLo.Gameplay.Domain.Tests
{
    public sealed class OnlinePickupFocusTests
    {
        static GroundItem Drop(string id, float x, long unlock = 0, long expires = 60) =>
            new GroundItem { id = id, position = Vector2.right * x, unlock = unlock, expires = expires };

        [Test]
        public void NearestAvailableDropWinsAtTheRangeBoundary()
        {
            var focus = new OnlinePickupFocus();
            focus.Consider(Drop("locked", 0, unlock: 11), Vector2.zero, 10);
            focus.Consider(Drop("expired", 0, expires: 10), Vector2.zero, 10);
            focus.Consider(Drop("far", 1.51f), Vector2.zero, 10);
            Assert.That(focus.Id, Is.Null);
            focus.Consider(Drop("edge", 1.5f, unlock: 10), Vector2.zero, 10);
            Assert.That(focus.Id, Is.EqualTo("edge"));
            focus.Consider(Drop("near", .6f), Vector2.zero, 10);
            Assert.That(focus.Id, Is.EqualTo("near"));
        }

        [Test]
        public void HuntingIgnoresPublicDropsEvenAfterProtectionExpires()
        {
            var focus = new OnlinePickupFocus();
            var owned = Drop("mine", 3.5f);
            owned.owned = true;
            var other = Drop("other", .25f, unlock: 1);
            focus.Consider(other, Vector2.zero, 10, hunting: true);
            focus.Consider(owned, Vector2.left * .01f, 10, hunting: true);
            focus.Consider(owned, Vector2.zero, 60, hunting: true);
            Assert.That(focus.Id, Is.Null);
            focus.Consider(owned, Vector2.zero, 10, hunting: true);
            focus.Consider(other, Vector2.zero, 10, hunting: true);
            Assert.That(focus.Id, Is.EqualTo("mine"));
            Assert.That(focus.Matches(owned, Vector2.zero, 10), Is.False);
            Assert.That(focus.Matches(owned, Vector2.right * 2, 10), Is.True);
            focus.Consider(other, Vector2.zero, 10);
            Assert.That(focus.Id, Is.EqualTo("other"));
        }

        [Test]
        public void PressDoesNotSwitchToAnotherInstanceAtTheSamePosition()
        {
            var focus = new OnlinePickupFocus();
            var item = Drop("original", .5f);
            focus.Consider(item, Vector2.zero, 1);
            focus.Consider(Drop("second", .5f), Vector2.zero, 1);
            Assert.That(focus.Matches(item, Vector2.zero, 1), Is.True);
            Assert.That(focus.Matches(Drop("second", .5f), Vector2.zero, 1), Is.False);
            Assert.That(focus.Matches(item, Vector2.zero, 60), Is.False);
            Assert.That(focus.Matches(item, Vector2.left * 2, 1), Is.False);
            item.removed = true;
            Assert.That(focus.Matches(item, Vector2.zero, 1), Is.False);
        }
    }
}
