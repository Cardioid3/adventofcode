const cellSize = 8;
const colorMap = { // rgb
    'X': [80, 158, 186],
    'M': [85, 171, 56],
    'A': [207, 164, 77],
    'S': [231, 92, 79]
};
function rgb(arr) {
    return `rgb(${arr[0]},${arr[1]},${arr[2]})`;
}
function setStroke(ctx) {
    ctx.strokeStyle = 'white';
    ctx.strokeWidth = 3;
    ctx.lineCap = 'round';
}


// Create three containers for canvases with corresponding contexts
const grid = { 'canvas': document.createElement('canvas') };
const parts = [
    { 'canvas': document.createElement('canvas') },
    { 'canvas': document.createElement('canvas') }
]
for (let c of [grid, ...parts]) {
    c.ctx = c.canvas.getContext('2d')
}

// Add canvases and legend to page
dayBody.append($('<p>').addClass('legend').append(
    $('<span>').append(
        $('<span>').text('X').css('background-color', rgb(colorMap['X'])),
        $('<span>').text('M').css('background-color', rgb(colorMap['M'])),
        $('<span>').text('A').css('background-color', rgb(colorMap['A'])),
        $('<span>').text('S').css('background-color', rgb(colorMap['S']))
    )
));
dayBody.append(parts[0].canvas, parts[1].canvas);

let gridLoaded = false;
let gridImage = null;
const gridLines = [];

socket.on('gridData', (lines) => {
    if (gridLoaded) { return; }
    gridLines.push(...lines);
})

socket.on('gridSize', (height, width) => {
    if (!gridLoaded) {
        // Set canvas sizes
        for (let c of [grid, ...parts]) {
            c.canvas.height = cellSize * height;
            c.canvas.width = cellSize * width;
            c.ctx.clearRect(0, 0, cellSize * width, cellSize * height);
        }

        // Draw data
        let y = 0;
        for (const line of gridLines) {
            let x = 0;
            for (const char of line.split('')) {
                const rgb = colorMap[char];
                grid.ctx.fillStyle = `rgb(${rgb[0]},${rgb[1]},${rgb[2]})`;
                grid.ctx.fillRect(x * cellSize, y * cellSize, cellSize, cellSize);
                x++;
            }
            y++;
        }
    }

    // Copy grid to visible canvases
    for (let c of parts) {
        c.ctx.drawImage(grid.canvas, 0, 0);
        setStroke(c.ctx);
    }

    gridLoaded = true;
});

socket.on('drawLines', (part, lines) => {
    const ctx = parts[part - 1].ctx;
    for (let line of lines) {
        // Move endpoints to cell centres & offset them outwards
        const y0 = line[0] + 0.5 - 0.15 * Math.sign(line[2] - line[0]);
        const x0 = line[1] + 0.5 - 0.15 * Math.sign(line[3] - line[1]);
        const y1 = line[2] + 0.5 + 0.15 * Math.sign(line[2] - line[0]);
        const x1 = line[3] + 0.5 + 0.15 * Math.sign(line[3] - line[1]);
        ctx.moveTo(x0 * cellSize, y0 * cellSize);
        ctx.lineTo(x1 * cellSize, y1 * cellSize);
    }
    ctx.stroke();
});