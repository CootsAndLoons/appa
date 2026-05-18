test CreateSimpleMeeting {
  functions [Extract]
  args {
    history []
    user_message "Schedule a team standup tomorrow at 9am in the conference room"
    today "2026-05-18"
  }
}

test CreateEventWithEndTime {
  functions [Extract]
  args {
    history []
    user_message "Book a dentist appointment on May 25th from 2pm to 3pm at Downtown Dental"
    today "2026-05-18"
  }
}

test CreateEventWithPeople {
  functions [Extract]
  args {
    history []
    user_message "Set up a lunch with Alice and Bob on Friday at noon at the Italian place"
    today "2026-05-18"
  }
}

// --- Multiple events in one message ---

test CreateMultipleEvents {
  functions [Extract]
  args {
    history []
    user_message "I need to schedule a morning jog at 7am and a project review at 3pm on Wednesday"
    today "2026-05-18"
  }
}

test CreateTwoEventsWithDifferentDays {
  functions [Extract]
  args {
    history []
    user_message "Create a yoga class on Monday at 6pm and a doctor visit on Thursday at 10am"
    today "2026-05-18"
  }
}

// --- Partial info (should trigger missing fields) ---

test CreateEventMissingTime {
  functions [Extract]
  args {
    history []
    user_message "I want to schedule a meeting with Sarah"
    today "2026-05-18"
  }
}

test CreateEventMissingWhat {
  functions [Extract]
  args {
    history []
    user_message "Put something on my calendar for tomorrow at 4pm"
    today "2026-05-18"
  }
}

test CreateEventMinimalInfo {
  functions [Extract]
  args {
    history []
    user_message "Add an event next Tuesday"
    today "2026-05-18"
  }
}

// --- Relative date expressions ---

test CreateEventRelativeDate {
  functions [Extract]
  args {
    history []
    user_message "Remind me to call the plumber the day after tomorrow at 10am"
    today "2026-05-18"
  }
}

test CreateEventNextWeek {
  functions [Extract]
  args {
    history []
    user_message "Schedule a haircut next Saturday morning at 11am"
    today "2026-05-18"
  }
}

// --- Conversation history providing context ---

test CreateEventWithHistory {
  functions [Extract]
  args {
    history [
      {"role": "user", "content": "I'm thinking about getting together with the team"},
      {"role": "assistant", "content": "Sounds great! When would you like to schedule it?"}
    ]
    user_message "Let's do it Thursday at 5pm at the rooftop bar"
    today "2026-05-18"
  }
}

test CreateEventClarifyingFromHistory {
  functions [Extract]
  args {
    history [
      {"role": "user", "content": "I need to meet with my professor"},
      {"role": "assistant", "content": "Sure! When and where should I schedule the meeting?"}
    ]
    user_message "Tomorrow at 2pm in his office, room 301"
    today "2026-05-18"
  }
}

// --- Edge cases ---

test CreateAllDayEvent {
  functions [Extract]
  args {
    history []
    user_message "Block off all of June 1st for moving day"
    today "2026-05-18"
  }
}

test CreateEventInformalLanguage {
  functions [Extract]
  args {
    history []
    user_message "yo can you throw a birthday party for Jake on the 30th at 7pm at my place"
    today "2026-05-18"
  }
}

test CreateEventWithDuration {
  functions [Extract]
  args {
    history []
    user_message "I have a 2 hour workshop on data science next Monday starting at 1pm in building B"
    today "2026-05-18"
  }
}
