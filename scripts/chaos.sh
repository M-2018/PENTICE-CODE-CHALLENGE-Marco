#!/bin/bash
set -e
BASE="http://localhost:5000"

echo "1. Get JWT..."
TOKEN=$(curl -s -X POST "$BASE/auth/token" \
  -H "Content-Type: application/json" \
  -d '{"clientId":"demo","clientSecret":"demo"}' | jq -r .token)

echo "2. Guest offline..."
curl -s -X POST "$BASE/guest/mode" \
  -H "Content-Type: application/json" -d '{"mode":"offline"}' > /dev/null

echo "3. Create booking..."
curl -s -X POST "$BASE/bookings" \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"reservationId":"R123","guest":"ana@example.com"}'
echo

echo "4. Waiting for retries (5s)..."
sleep 5

echo "5. Guest online..."
curl -s -X POST "$BASE/guest/mode" \
  -H "Content-Type: application/json" -d '{"mode":"online"}' > /dev/null

echo "6. Waiting for next retry (10s)..."
sleep 10

echo "7. Check inbox..."
curl -s "$BASE/guest/inbox" | jq .

echo "8. Check status..."
curl -s -H "Authorization: Bearer $TOKEN" "$BASE/bookings/R123/status" | jq .