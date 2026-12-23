using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Relay.Game.TestKit;
using Relay.Protocol;
using Relay.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityStandIns;

namespace Relay.Game.Tests
{
    /// <summary>T-121: what the news say.</summary>
    public class MatchTextTests : SmithStage
    {
        [Test]
        public void Names_the_taker()
        {
            Join();
            Play(100, 104);
            server.Announce(104, MatchEventKind.HeroFell, Foe, Foe - 3, 404);
            server.Announce(104, MatchEventKind.HeroFell, Me, Foe + 1, 404);
            server.Announce(104, MatchEventKind.HeroFell, Friend, EntityIds.None, 404);
            Play(106, 108);
            Assert.IsTrue(Says("YOU took RED Jinwoo Bot down"));
            Assert.IsTrue(Says("Li (Braum) took YOU down"));
            Assert.IsTrue(Says("BLUE Braum Bot has fallen"));
            server.Happen(110, 5, EntityIds.Smith, Me, SimEventKind.Damage, 180);
            Assert.AreEqual("the Smith", MatchText.NameOf(EntityIds.Smith, Me));
        }
    }
}
