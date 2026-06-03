const canvas = document.getElementById("canvas");
const ctx = canvas.getContext("2d");

const SQUARE_SIZE = 15;
const GAP = 6;
const CYCLE_DURATION = 6000;

let squares = [];

function buildGrid() {
  canvas.width = window.innerWidth;
  canvas.height = window.innerHeight;

  const cols = Math.floor((canvas.width + GAP) / (SQUARE_SIZE + GAP));
  const rows = Math.floor((canvas.height + GAP) / (SQUARE_SIZE + GAP));

  const gridWidth = cols * SQUARE_SIZE + (cols - 1) * GAP;
  const gridHeight = rows * SQUARE_SIZE + (rows - 1) * GAP;
  const offsetX = (canvas.width - gridWidth) / 2;
  const offsetY = (canvas.height - gridHeight) / 2;

  squares = [];
  for (let row = 0; row < rows; row++) {
    for (let col = 0; col < cols; col++) {
      squares.push({
        x: offsetX + col * (SQUARE_SIZE + GAP),
        y: offsetY + row * (SQUARE_SIZE + GAP),
        phase: Math.random(),
      });
    }
  }
}

buildGrid();
window.addEventListener("resize", buildGrid);

function animate(time) {
  ctx.fillStyle = "#111";
  ctx.fillRect(0, 0, canvas.width, canvas.height);

  for (const sq of squares) {
    const t = (time / CYCLE_DURATION + sq.phase) % 1;
    const pulse = 0.5 + 0.5 * Math.sin(t * Math.PI * 2);
    ctx.fillStyle = `rgba(224, 224, 224, ${pulse})`;
    ctx.fillRect(sq.x, sq.y, SQUARE_SIZE, SQUARE_SIZE);
  }

  const cx = canvas.width / 2;
  const cy = canvas.height / 2;
  const radius = Math.sqrt(cx * cx + cy * cy) * 0.8;
  const gradient = ctx.createRadialGradient(cx, cy, 0, cx, cy, radius);
  gradient.addColorStop(0, "rgba(0, 0, 0, 1)");
  gradient.addColorStop(1, "rgba(0, 0, 0, 0)");

  ctx.globalCompositeOperation = "destination-in";
  ctx.fillStyle = gradient;
  ctx.fillRect(0, 0, canvas.width, canvas.height);
  ctx.globalCompositeOperation = "source-over";

  requestAnimationFrame(animate);
}

requestAnimationFrame(animate);
