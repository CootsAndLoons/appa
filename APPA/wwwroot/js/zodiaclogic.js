document.addEventListener("DOMContentLoaded", function () {
    const input = document.getElementById("Input_Birthday");
    if (!input) return;

    input.addEventListener("change", function () {
        const d = new Date(this.value);
        const m = d.getUTCMonth() + 1, day = d.getUTCDate();
        const signs = [
            ["Capricorn", [12, 22], [1, 19]], ["Aquarius", [1, 20], [2, 18]],
            ["Pisces", [2, 19], [3, 20]], ["Aries", [3, 21], [4, 19]],
            ["Taurus", [4, 20], [5, 20]], ["Gemini", [5, 21], [6, 20]],
            ["Cancer", [6, 21], [7, 22]], ["Leo", [7, 23], [8, 22]],
            ["Virgo", [8, 23], [9, 22]], ["Libra", [9, 23], [10, 22]],
            ["Scorpio", [10, 23], [11, 21]], ["Sagittarius", [11, 22], [12, 21]]
        ];

        const match = signs.find(([, s, e]) =>
            (m === s[0] && day >= s[1]) || (m === e[0] && day <= e[1]));

        if (match) {
            document.getElementById("zodiac-img").src = window.location.origin + "/images/zodiac/" + match[0].toLowerCase() + ".jpg";
            document.getElementById("zodiac-name").textContent = match[0];
            document.getElementById("zodiac-display").style.display = "block";
        }
    });
});
