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
            activeEventId = info.event.id;
            document.getElementById("edit-what").value = info.event.title;
            document.getElementById("edit-who").value = info.event.extendedProps.who;
            document.getElementById("edit-where").value =
                info.event.extendedProps.where;

            const when = new Date(info.event.start);
            const local = new Date(when - when.getTimezoneOffset() * 60000)
                .toISOString()
                .slice(0, 16);
            document.getElementById("edit-when").value = local;

            new bootstrap.Modal(document.getElementById("eventModal")).show();
        },
    });

    calendar.render(); // inside DOMContentLoaded
});