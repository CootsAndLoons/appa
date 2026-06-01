document.addEventListener("DOMContentLoaded", function () {
    const input = document.getElementById("Input_Birthday");
    if (!input) return;

    input.addEventListener("change", function () {
        const d = new Date(this.value);
        const m = d.getUTCMonth() + 1;
        const day = d.getUTCDate();

        function getSign(m, day) {
            if ((m === 3 && day >= 21) || (m === 4 && day <= 19)) return "Aries";
            if ((m === 4 && day >= 20) || (m === 5 && day <= 20)) return "Taurus";
            if ((m === 5 && day >= 21) || (m === 6 && day <= 20)) return "Gemini";
            if ((m === 6 && day >= 21) || (m === 7 && day <= 22)) return "Cancer";
            if ((m === 7 && day >= 23) || (m === 8 && day <= 22)) return "Leo";
            if ((m === 8 && day >= 23) || (m === 9 && day <= 22)) return "Virgo";
            if ((m === 9 && day >= 23) || (m === 10 && day <= 22)) return "Libra";
            if ((m === 10 && day >= 23) || (m === 11 && day <= 21)) return "Scorpio";
            if ((m === 11 && day >= 22) || (m === 12 && day <= 21)) return "Sagittarius";
            if ((m === 12 && day >= 22) || (m === 1 && day <= 19)) return "Capricorn";
            if ((m === 1 && day >= 20) || (m === 2 && day <= 18)) return "Aquarius";
            if ((m === 2 && day >= 19) || (m === 3 && day <= 20)) return "Pisces";
        }

        const sign = getSign(m, day);
        if (!sign) return;

        const img = document.getElementById("zodiac-img");
        const name = document.getElementById("zodiac-name");
        const display = document.getElementById("zodiac-display");

        
        img.style.animation = "none";
        img.offsetHeight;
        img.style.animation = "";

        img.src = "/icons/" + sign.toLowerCase() + ".svg";
        name.textContent = sign;
        display.style.display = "block";
    });
});