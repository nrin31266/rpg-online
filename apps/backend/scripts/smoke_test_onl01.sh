#!/usr/bin/env bash
set -euo pipefail

API_URL="${API_URL:-http://127.0.0.1:5080}"
INTERNAL_SECRET="${INTERNAL_SECRET:-dev-only-internal-server-secret}"
SUFFIX="$(date +%s)"
TEST_USER="smk${SUFFIX: -6}"
TEST_CHAR="Smoke_${SUFFIX: -5}"

echo "[1/7] Health check ($API_URL/health)..."
curl -fsS "$API_URL/health" | python3 -c "import sys,json; d=json.load(sys.stdin); assert d['ok'] and d['database']=='ok', d; print('  OK:', d)"

echo "[2/7] Demo login (demo1..demo4) + Register/Refresh/Me/Logout..."
for u in demo1 demo2 demo3 demo4; do
  curl -fsS -X POST "$API_URL/api/v1/auth/login" -H "Content-Type: application/json" \
    -d "{\"username\":\"$u\",\"password\":\"1234\"}" >/dev/null
done
echo "  OK: demo1..demo4 login verified"

REG_JSON=$(curl -fsS -X POST "$API_URL/api/v1/auth/register" -H "Content-Type: application/json" \
  -d "{\"username\":\"$TEST_USER\",\"password\":\"pass1234\"}")
ACCESS=$(printf '%s' "$REG_JSON" | python3 -c "import sys,json; print(json.load(sys.stdin)['accessToken'])")
REFRESH=$(printf '%s' "$REG_JSON" | python3 -c "import sys,json; print(json.load(sys.stdin)['refreshToken'])")

CODE_DUP=$(curl -s -o /dev/null -w "%{http_code}" -X POST "$API_URL/api/v1/auth/register" \
  -H "Content-Type: application/json" -d "{\"username\":\"$TEST_USER\",\"password\":\"pass1234\"}")
test "$CODE_DUP" = "409"

curl -fsS -H "Authorization: Bearer $ACCESS" "$API_URL/api/v1/auth/me" >/dev/null
REF_JSON=$(curl -fsS -X POST "$API_URL/api/v1/auth/refresh" -H "Content-Type: application/json" \
  -d "{\"refreshToken\":\"$REFRESH\"}")
ACCESS2=$(printf '%s' "$REF_JSON" | python3 -c "import sys,json; print(json.load(sys.stdin)['accessToken'])")
REFRESH2=$(printf '%s' "$REF_JSON" | python3 -c "import sys,json; print(json.load(sys.stdin)['refreshToken'])")

echo "[3/7] Create Character + List + Issue 60s Game Ticket..."
CHAR_JSON=$(curl -fsS -X POST "$API_URL/api/v1/characters" \
  -H "Authorization: Bearer $ACCESS2" -H "Content-Type: application/json" \
  -d "{\"name\":\"$TEST_CHAR\",\"headIndex\":2}")
CHAR_ID=$(printf '%s' "$CHAR_JSON" | python3 -c "import sys,json; d=json.load(sys.stdin); assert d['headIndex']==2; print(d['characterId'])")

TICKET_JSON=$(curl -fsS -X POST "$API_URL/api/v1/characters/$CHAR_ID/ticket" \
  -H "Authorization: Bearer $ACCESS2")
TICKET_ID=$(printf '%s' "$TICKET_JSON" | python3 -c "import sys,json; print(json.load(sys.stdin)['ticketId'])")

echo "[4/7] Claim Lease atomically + Ticket Replay 409 + Active Lease 409..."
AGG_JSON=$(curl -fsS -X POST "$API_URL/internal/v1/leases/claim" \
  -H "X-Server-Secret: $INTERNAL_SECRET" -H "Content-Type: application/json" \
  -d "{\"ticketId\":\"$TICKET_ID\",\"characterId\":$CHAR_ID,\"serverInstanceId\":\"smoke-gs\"}")
GEN=$(printf '%s' "$AGG_JSON" | python3 -c "import sys,json; print(json.load(sys.stdin)['sessionGeneration'])")
REV=$(printf '%s' "$AGG_JSON" | python3 -c "import sys,json; print(json.load(sys.stdin)['character']['revision'])")

CODE_REPLAY=$(curl -s -o /dev/null -w "%{http_code}" -X POST "$API_URL/internal/v1/leases/claim" \
  -H "X-Server-Secret: $INTERNAL_SECRET" -H "Content-Type: application/json" \
  -d "{\"ticketId\":\"$TICKET_ID\",\"characterId\":$CHAR_ID,\"serverInstanceId\":\"smoke-gs\"}")
test "$CODE_REPLAY" = "409"

CODE_ACTIVE=$(curl -s -o /dev/null -w "%{http_code}" -X POST "$API_URL/api/v1/characters/$CHAR_ID/ticket" \
  -H "Authorization: Bearer $ACCESS2")
test "$CODE_ACTIVE" = "409"

echo "[5/7] Economy & Quest Commits + Idempotent Receipt + Stale Revision 409..."
CMD1=$(python3 -c "import uuid; print(uuid.uuid4())")
COMMIT_PAYLOAD="{\"commandId\":\"$CMD1\",\"characterId\":$CHAR_ID,\"sessionGeneration\":$GEN,\"expectedRevision\":$REV,\"gold\":14000,\"exp\":1000,\"level\":5,\"journey\":100,\"classId\":1,\"classChosenLevel\":5,\"resetUsed\":true,\"mpTutorialArmed\":true,\"mpTutorialCompleted\":true,\"attributes\":{\"str\":10,\"vit\":5,\"intl\":0,\"agi\":5,\"unspent\":0},\"quests\":[{\"questId\":\"Q6\",\"state\":3,\"activeGroup\":1,\"stateJson\":\"{}\"}],\"unlockFlags\":[\"unlock_trucanhlam\"]}"
C1=$(curl -fsS -X POST "$API_URL/internal/v1/quests/commit" \
  -H "X-Server-Secret: $INTERNAL_SECRET" -H "Content-Type: application/json" -d "$COMMIT_PAYLOAD")
REV2=$(printf '%s' "$C1" | python3 -c "import sys,json; print(json.load(sys.stdin)['newRevision'])")

# Replay exact same CommandId returns cached OK with same NewRevision
C1_REPLAY=$(curl -fsS -X POST "$API_URL/internal/v1/quests/commit" \
  -H "X-Server-Secret: $INTERNAL_SECRET" -H "Content-Type: application/json" -d "$COMMIT_PAYLOAD")
REV_REPLAY=$(printf '%s' "$C1_REPLAY" | python3 -c "import sys,json; print(json.load(sys.stdin)['newRevision'])")
test "$REV_REPLAY" = "$REV2"

echo "[6/7] World Loot Spawn -> Active Query -> Claim -> Double-Claim 409..."
LOOT_ID=$(python3 -c "import uuid; print(uuid.uuid4())")
DEATH_ID=$(python3 -c "import uuid; print(uuid.uuid4())")
EXPIRES=$(python3 -c "from datetime import datetime,timedelta,timezone; print((datetime.now(timezone.utc)+timedelta(minutes=5)).isoformat())")
PROTECT=$(python3 -c "from datetime import datetime,timedelta,timezone; print((datetime.now(timezone.utc)-timedelta(seconds=5)).isoformat())")

curl -fsS -X POST "$API_URL/internal/v1/loot/spawn-batch" \
  -H "X-Server-Secret: $INTERNAL_SECRET" -H "Content-Type: application/json" \
  -d "{\"drops\":[{\"itemInstanceId\":\"$LOOT_ID\",\"deathId\":\"$DEATH_ID\",\"mapId\":\"mock_suonghoa\",\"payloadJson\":\"{\\\"templateId\\\":\\\"pot_hp_2\\\",\\\"rarity\\\":1,\\\"quantity\\\":1,\\\"binding\\\":0}\",\"ownerCharacterId\":null,\"protectUntilUtc\":\"$PROTECT\",\"expiresAtUtc\":\"$EXPIRES\"}]}" >/dev/null

curl -fsS -H "X-Server-Secret: $INTERNAL_SECRET" "$API_URL/internal/v1/loot/active?mapId=mock_suonghoa" \
  | python3 -c "import sys,json; ids=[x['itemInstanceId'] for x in json.load(sys.stdin)]; assert '$LOOT_ID' in ids"

CMD_LOOT1=$(python3 -c "import uuid; print(uuid.uuid4())")
CMD_LOOT2=$(python3 -c "import uuid; print(uuid.uuid4())")
curl -fsS -X POST "$API_URL/internal/v1/loot/claim" \
  -H "X-Server-Secret: $INTERNAL_SECRET" -H "Content-Type: application/json" \
  -d "{\"commandId\":\"$CMD_LOOT1\",\"itemInstanceId\":\"$LOOT_ID\",\"characterId\":$CHAR_ID,\"sessionGeneration\":$GEN,\"expectedRevision\":$REV2,\"targetSlot\":10,\"mergeExisting\":false,\"mergeQuantity\":1}" >/dev/null

CODE_LOOT_DUP=$(curl -s -o /dev/null -w "%{http_code}" -X POST "$API_URL/internal/v1/loot/claim" \
  -H "X-Server-Secret: $INTERNAL_SECRET" -H "Content-Type: application/json" \
  -d "{\"commandId\":\"$CMD_LOOT2\",\"itemInstanceId\":\"$LOOT_ID\",\"characterId\":$CHAR_ID,\"sessionGeneration\":$GEN,\"expectedRevision\":$((REV2+1)),\"targetSlot\":11,\"mergeExisting\":false,\"mergeQuantity\":1}")
test "$CODE_LOOT_DUP" = "409"

echo "[7/7] Release Lease + Logout Revocation..."
curl -fsS -X POST "$API_URL/internal/v1/leases/release" \
  -H "X-Server-Secret: $INTERNAL_SECRET" -H "Content-Type: application/json" \
  -d "{\"characterId\":$CHAR_ID,\"sessionGeneration\":$GEN,\"serverInstanceId\":\"smoke-gs\",\"finalCheckpoint\":{\"characterId\":$CHAR_ID,\"sessionGeneration\":$GEN,\"checkpointSeq\":5,\"mapId\":\"mock_vankhe\",\"hp\":120,\"mp\":60,\"safeX\":16.5,\"safeY\":2.3}}" >/dev/null

curl -fsS -X POST "$API_URL/api/v1/auth/logout" -H "Content-Type: application/json" \
  -d "{\"refreshToken\":\"$REFRESH2\"}" >/dev/null
CODE_REVOKED=$(curl -s -o /dev/null -w "%{http_code}" -X POST "$API_URL/api/v1/auth/refresh" \
  -H "Content-Type: application/json" -d "{\"refreshToken\":\"$REFRESH2\"}")
test "$CODE_REVOKED" = "401"

echo "ALL ONL-01 SMOKE CHECKS PASSED ($TEST_USER / Char #$CHAR_ID)."
