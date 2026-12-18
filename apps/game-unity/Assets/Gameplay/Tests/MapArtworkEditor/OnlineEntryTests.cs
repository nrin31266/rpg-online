using System;
using System.Threading.Tasks;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes.Online;
using HuyenLo.Probes.Simulation;
using static HuyenLo.Probes.Simulation.ArenaMockZoneManager;
using NUnit.Framework;

namespace HuyenLo.MapArtwork.Tests
{
    public sealed class OnlineEntryTests
    {
        [TestCase(UnityEngine.RuntimePlatform.OSXPlayer, "HuyenLo.app/Contents")]
        [TestCase(UnityEngine.RuntimePlatform.WindowsPlayer, "HuyenLo_Data")]
        [TestCase(UnityEngine.RuntimePlatform.LinuxPlayer, "HuyenLo_Data")]
        public void WorldConfigIsOutsideThePlayerData(UnityEngine.RuntimePlatform platform, string data)
        {
            var root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "Huyền Lộ");
            Assert.AreEqual(System.IO.Path.Combine(root, "huyenlo-server.json"),
                OnlineConfig.WorldConfigPath(System.IO.Path.Combine(root, data), platform));
        }

        [TestCase("Q1", QuestState.Available, 0, 0, VanKheZoneId)]
        [TestCase("Q2", QuestState.InProgress, 0, 0, ThanhTrucVienZoneId)]
        [TestCase("Q2", QuestState.ReadyToTurnIn, 1, 0, VanKheZoneId)]
        [TestCase("Q6", QuestState.ReadyToTurnIn, 7, 0, ThanhTrucVienZoneId)]
        [TestCase("Q11", QuestState.InProgress, 4, 4, TrucAnhLamZoneId)]
        [TestCase("Q11", QuestState.InProgress, 5, 5, BachVanNhaiZoneId)]
        [TestCase("Q11", QuestState.InProgress, 5, 3, XichNhamCocZoneId)]
        [TestCase("Q4", QuestState.InProgress, 4, 0, null)]
        [TestCase("Q12", QuestState.Completed, 0, 0, null)]
        public void GuideUsesCommittedStepAndUnplacedSeals(string id, QuestState state, int step, int placed, string expected)
        {
            Assert.AreEqual(expected, QuestSession.QuestDestination(QuestCatalog.Get(id), state, 2, step, placed));
        }

        [Test]
        public void GuideOnlyPointsToTheNextConnectedMap()
        {
            Assert.AreEqual(SuongHoaZoneId, QuestSession.NextQuestZone(VanKheZoneId, CoAnCamDiaZoneId));
            Assert.AreEqual(TrucAnhLamZoneId, QuestSession.NextQuestZone(BachVanNhaiZoneId, ThanhTrucVienZoneId));
            Assert.IsNull(QuestSession.NextQuestZone(VanKheZoneId, VanKheZoneId));
            Assert.IsNull(QuestSession.NextQuestZone(LuanVoDaiZoneId, VanKheZoneId));
        }

        [TestCase("-offline", true)]
        [TestCase("--offline", true)]
        [TestCase("--online", false)]
        [TestCase("other-offline", false)]
        public void OfflineFlagsAreExact(string flag, bool expected)
        {
            Assert.AreEqual(expected, OnlineConfig.IsOfflineRequested(new[] { "client", flag }));
        }

        [TestCase("http://127.0.0.1:5080", true)]
        [TestCase("https://example.org/huyenlo/", true)]
        [TestCase("ftp://example.org", false)]
        [TestCase("https://user@example.org", false)]
        [TestCase("http://example.org:65536", false)]
        [TestCase("not a url", false)]
        public void ApiAddressRequiresHttpAndNoCredentials(string url, bool expected)
        {
            Assert.AreEqual(expected, OnlineConfig.IsValidApiUrl(url));
        }

        [TestCase("http://192.168.1.10", "LAN", "", false)]
        [TestCase("https://192.168.1.10", "LAN", "deadbeef", false)]
        [TestCase("https://user:pw@example.org", "QA", "", false)]
        [TestCase("https://example.org", "", "", false)]
        [TestCase("https://example.org", "QA", "", true)]
        [TestCase("https://192.168.1.10", "LAN", "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", true)]
        public void InstalledEndpointRequiresHttpsAndWellFormedIdentity(string api, string world, string pin, bool valid)
        {
            Assert.AreEqual(valid, new OnlineEndpoint { apiUrl = api, world = world, gamePort = 7770, certificateSha256 = pin }.Valid);
        }

        [Test]
        public void InstalledWorldRestrictsUdpDestination()
        {
            var entry = new OnlineEndpoint { apiUrl = "https://example.org:8443", gamePort = 7770, world = "test" };
            Assert.IsTrue(entry.Accepts("EXAMPLE.org", 7770));
            Assert.IsFalse(entry.Accepts("example.org", 7771));
            Assert.IsFalse(entry.Accepts("example.org.invalid", 7770));
        }

        [Test]
        public void TicketRequiresTheSelectedCharacterUnexpiredIdAndValidEndpoint()
        {
            var now = DateTimeOffset.UtcNow;
            var ticket = new OnlineTicketResponse
            {
                characterId = 31, ticketId = Guid.NewGuid().ToString(),
                gameServerHost = "server.example.org", gameServerPort = 17770,
                expiresAtUtc = now.AddSeconds(60).ToString("O")
            };
            Assert.IsTrue(ticket.IsValidFor(31, now, out var deadline));
            Assert.AreEqual(now.AddSeconds(60), deadline);
            Assert.IsFalse(ticket.IsValidFor(32, now, out _));
            Assert.IsFalse(ticket.IsValidFor(31, deadline, out _));
            ticket.gameServerPort = 65536;
            Assert.IsFalse(ticket.IsValidFor(31, now, out _));
            ticket.gameServerPort = 7770;
            ticket.gameServerHost = "";
            Assert.IsFalse(ticket.IsValidFor(31, now, out _));
            ticket.gameServerHost = "127.0.0.1";
            ticket.ticketId = "";
            Assert.IsFalse(ticket.IsValidFor(31, now, out _));
        }

        [Test]
        public void RosterPreservesSelectionByIdButLoginDiscardsThePreviousTicket()
        {
            var session = new OnlineSessionState();
            var one = new OnlineCharacterSummary { characterId = 1, headIndex = 2 };
            var two = new OnlineCharacterSummary { characterId = 2, headIndex = 0 };
            session.SetCharacters(new[] { one, two });
            session.selectedCharacter = two;
            var updated = new OnlineCharacterSummary { characterId = 2, headIndex = 0, level = 7 };
            session.SetCharacters(new[] { updated, one });
            Assert.AreSame(updated, session.selectedCharacter);
            session.activeTicket = new OnlineTicketResponse();
            session.ApplyLogin(new OnlineAuthResponse { accountId = 17, characters = new[] { one } });
            Assert.IsNull(session.activeTicket);
            Assert.AreSame(one, session.selectedCharacter);
            session.Clear();
            Assert.IsNull(session.selectedCharacter);
            Assert.IsEmpty(session.characters);
        }

        [Test]
        public async Task LateUnauthorizedResponseCannotReplayOnANewLoginToTheSameAccount()
        {
            var session = new OnlineSessionState { accountId = 19, accessToken = "first", refreshToken = "old" };
            var pending = new TaskCompletionSource<OnlineApiResult<OnlineTicketResponse>>();
            int attempts = 0;
            var request = session.AuthorizedAsync(_ =>
            {
                attempts++;
                return pending.Task;
            });
            session.ApplyLogin(new OnlineAuthResponse { accountId = 19, accessToken = "second", refreshToken = "new" });
            pending.SetResult(new OnlineApiResult<OnlineTicketResponse> { statusCode = 401 });
            Assert.IsFalse((await request).ok);
            Assert.AreEqual(1, attempts);
            Assert.AreEqual("second", session.accessToken);
        }

        [TestCase(0)]
        [TestCase(403)]
        [TestCase(409)]
        public async Task NeverReplayAnUncertainOrForbiddenMutation(int status)
        {
            var session = new OnlineSessionState { accountId = 19, refreshToken = "fixture" };
            int attempts = 0;
            var response = await session.AuthorizedAsync(_ =>
            {
                attempts++;
                return Task.FromResult(new OnlineApiResult<OnlineTicketResponse> { statusCode = status });
            });
            Assert.AreEqual(1, attempts);
            Assert.AreEqual(status, response.statusCode);
        }
    }
}
