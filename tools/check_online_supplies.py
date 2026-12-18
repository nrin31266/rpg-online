"""Check opt-in auto supplies with two Linux QA players on disposable loopback services."""

import asyncio
import os
import re
from types import SimpleNamespace

from check_online_economy import Avatar, FOOD, HP, MP, provision
from check_online_quests import VILLAGE, api, close_players, parser_for_quests
from check_online_recovery import rebindable


async def exercise(args):
    api.API = "http://127.0.0.1:" + os.environ["HL_TEST_API_PORT"]
    args.logs = args.logs.resolve()
    args.logs.mkdir(parents=True)
    saved = SimpleNamespace(**provision("Supplies", 0, 32.25, 6.75))
    actor = Avatar(args, "Supplies", 0, saved)
    other = Avatar(args, "Empty", 1)
    rebindable(actor.link)
    team = [actor, other]

    def counts(player):
        return tuple(player.count(item) for item in (HP, MP, FOOD))

    def last_request(player):
        return int(re.findall(r"INVENTORY .*? request=(\d+)", player.log.read_text())[-1])

    try:
        await actor.start()
        await actor.snapshot()
        await other.start()
        await other.snapshot()
        await other.expect(f"JOIN id={actor.cid} ")
        revision, gold = actor.rev, actor.gold
        assert counts(actor) == (5, 5, 5)
        assert counts(other) == (0, 0, 0) and other.gold == 0
        assert last_request(actor) == 0
        print("PASS opt-in only, no starting items or gold on fresh player")

        # Lose the replies covering the first automatic debit. Rejoin with the
        # same settings. Wait for inventory, then issue MP and food one at a time.
        other.send("econ:Supplies:80:80:1")
        actor.link.mute_replies = True
        actor.send("econ:Supplies:20:20:1")
        await asyncio.sleep(5)
        actor.link.mute_replies = False
        await actor.expect("RECONNECT started")
        await actor.expect(f"WORLD_ENTER {VILLAGE} epoch=2")
        await actor.snapshot(1)
        assert counts(actor) == (4, 5, 5) and actor.rev == revision + 1
        await actor.snapshot(2)
        assert counts(actor) == (4, 4, 5) and actor.rev == revision + 2
        await actor.snapshot(3)
        first = await actor.expect(rf"MEAL id={FOOD} remaining=(\d+)")
        assert 0 < int(first[1]) <= 1800
        assert counts(actor) == (4, 4, 4) and actor.rev == revision + 3
        await asyncio.sleep(4)
        assert actor.gold == gold and last_request(actor) == 3 and last_request(other) == 0
        assert actor.link.dropped > 0 and "peers=1" in other.read()
        print("PASS lost HP reply and resumed MP/food, one of each, unchanged gold, no empty-bag requests")

        await actor.quit()
        await asyncio.sleep(2)
        again = Avatar(args, "RelogSupplies", 0, saved)
        team.append(again)
        await again.start()
        await again.snapshot()
        restored = await again.expect(rf"MEAL id={FOOD} remaining=(\d+)")
        assert 0 < int(restored[1]) < int(first[1]), "Food must remain active without resetting on a fresh login"
        print("PASS same meal on fresh login with elapsed wall time deducted")
        await asyncio.sleep(2)
        assert counts(again) == (4, 4, 4) and again.gold == gold and again.rev == actor.rev
        assert last_request(again) == 0
        assert "event=HealPotion" not in again.log.read_text() + other.log.read_text()
        # HP was already committed before recovery. Only MP is fresh this epoch.
        assert actor.log.read_text().count("event=HealPotion") == 1
        assert "POTION_CUE epoch=2 kind=Mp fx=fx_mp_aura" in actor.log.read_text()
        print("PASS restored HP debit silent, new MP effect exactly once on owner")
        print("PASS quantities persisted after logout, automatic consumption reset on fresh login")
    finally:
        await close_players(team)


if __name__ == "__main__":
    asyncio.run(exercise(parser_for_quests(__doc__).parse_args()))
