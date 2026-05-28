let calendar;
let activeEventId = null;

document.addEventListener("DOMContentLoaded", function () {
    const calendarEl = document.getElementById("calendar");

    calendar = new FullCalendar.Calendar(calendarEl, {
        initialView: "dayGridMonth",
        headerToolbar: {
            left: "prev,next today",
            center: "title",
            right: "dayGridMonth,timeGridWeek,timeGridDay",
        },
        events: "/Calendar?handler=Events",

        eventClick: function (info) {
            const props = info.event.extendedProps || {};

            document.getElementById("view-what").innerText = info.event.title || "";
            document.getElementById("view-who").innerText = props.who || "";
            document.getElementById("view-where").innerText = props.where || "";

            const start = info.event.start;
            const end = info.event.end;

            let timeText = "";

            if (start) {
                timeText += new Date(start).toLocaleString();
            }

            if (end) {
                timeText += " until " + new Date(end).toLocaleString();
            }

            document.getElementById("view-when").innerText = timeText || "No time set";

            new bootstrap.Modal(document.getElementById("eventModal")).show();
        }
    });

    calendar.render(); // inside DOMContentLoaded
});