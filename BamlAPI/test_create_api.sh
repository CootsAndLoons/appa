#!/usr/bin/env bash
# Test suite for the /Parse/ endpoint — focused on create + clarification flow.
# Start the API first: cd BamlAPI && uvicorn APPA:app --reload
# Usage: bash test_create_api.sh

BASE="http://127.0.0.1:8000"

run() {
  local label="$1"
  local body="$2"
  echo "============================================"
  echo "TEST: $label"
  echo "--------------------------------------------"
  curl -s -X POST "$BASE/Parse/" \
    -H "Content-Type: application/json" \
    -d "$body" | python3 -m json.tool
  echo ""
  echo ""
}

# -------------------------------------------------------
# 1. FULLY SPECIFIED — should NOT produce questions
# -------------------------------------------------------

run "Full event — no questions expected" '{
  "prompt": "Schedule a team standup tomorrow at 9am to 9:30am in the conference room with Alice and Bob",
  "history": []
}'

# -------------------------------------------------------
# 2. MISSING FIELDS — should trigger clarification questions
# -------------------------------------------------------

run "Missing time — should ask when" '{
  "prompt": "I need to set up a meeting with Sarah",
  "history": []
}'

run "Missing what — should ask what the event is" '{
  "prompt": "Put something on my calendar for tomorrow at 4pm",
  "history": []
}'

run "Missing everything except intent — should ask multiple questions" '{
  "prompt": "Add an event",
  "history": []
}'

run "Missing time and location" '{
  "prompt": "I want to have a birthday party for Jake with the whole team",
  "history": []
}'

run "Has who and when, missing what and where" '{
  "prompt": "Can you book something with Dave next Monday at 3pm?",
  "history": []
}'

# -------------------------------------------------------
# 3. FOLLOW-UP with history — user answers clarifying questions
# -------------------------------------------------------

run "Follow-up: user provides missing time after being asked" '{
  "prompt": "Make it at 2pm tomorrow in his office",
  "history": [
    {"role": "user", "content": "I need to meet with my professor"},
    {"role": "assistant", "content": "Sure! When and where should I schedule the meeting with your professor?"}
  ]
}'

run "Follow-up: user provides missing details in second message" '{
  "prompt": "Thursday at 5pm, rooftop bar, invite the whole team",
  "history": [
    {"role": "user", "content": "I want to organize a team happy hour"},
    {"role": "assistant", "content": "Sounds fun! When and where would you like to have it?"}
  ]
}'

run "Follow-up: user only partially answers — still missing end time" '{
  "prompt": "Let us do it at 3pm",
  "history": [
    {"role": "user", "content": "Schedule a workshop on data science"},
    {"role": "assistant", "content": "When should the workshop be?"}
  ]
}'

# -------------------------------------------------------
# 4. MULTIPLE CREATES — check all get parsed
# -------------------------------------------------------

run "Two events in one message" '{
  "prompt": "Schedule a gym session at 7am and a dinner with Lisa at 7pm on Friday",
  "history": []
}'

run "Three events, one missing details" '{
  "prompt": "I need a dentist appointment Wednesday at 10am, lunch with Tom at noon, and some kind of evening thing",
  "history": []
}'

# -------------------------------------------------------
# 5. EDGE CASES
# -------------------------------------------------------

run "Informal/slang language" '{
  "prompt": "yo throw a party for jake on the 30th at 7pm at my place",
  "history": []
}'

run "Ambiguous — is this create or query?" '{
  "prompt": "Do I have anything on Friday? If not, add a gym session at 6pm",
  "history": []
}'

run "Duration instead of end time" '{
  "prompt": "Book a 2-hour meeting with the design team on Monday at 1pm in room 204",
  "history": []
}'

run "Vague time reference" '{
  "prompt": "Schedule a call with the client sometime next week",
  "history": []
}'

echo "============================================"
echo "All tests complete."
