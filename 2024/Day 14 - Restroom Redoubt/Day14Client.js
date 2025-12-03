dayBody.on('dayLoaded', () => {
    const controls = $('<div>', { id: 'day14controls' });
    const stepper = new StepButton($('<span>').appendTo(controls), timer);
    socket.on('nextStep', (resolve) => {
        stepper.setFunction(resolve);
    });

    const runInterval = $('<input>', { id: 'runInterval', type: 'number' })
        .val(0).attr('min', 0);
    runInterval.on('change', () => {
        socket.emit('runInterval', day.sessionId, runInterval.val());
    });
    stepper.toggler.on('change', () => {
        runInterval.prop('disabled', stepper.toggler.prop('checked'));
    });
    controls.append($('<label>').append('Interval (ms): ', runInterval));

    const runTime = $('<input>', { id: 'runTime', type: 'number' })
        .val(0).attr('min', 0);
    runTime.on('change', () => {
        socket.emit('runTime', day.sessionId, runTime.val());
    });
    controls.append($('<label>').append('Time: ', runTime));

    const canvas = document.createElement('canvas');
    const ctx = canvas.getContext('2d');
    dayBody.append(controls, $('<div>', { id: 'day14canvas' }).append(canvas));

    let cellSize = 8;
    const bgColor = '#0a0a0a';
    const fgColor = '#fff';
    socket.on('gridSize', (width, height) => {
        cellSize = Math.max(8, 400 / width, 400 / height);
        canvas.width = cellSize * width;
        canvas.height = cellSize * height;

        ctx.fillStyle = bgColor;
        ctx.fillRect(0, 0, canvas.width, canvas.height);
    });

    socket.on('robotPos', (t, pos) => {
        runTime.val(t);

        ctx.globalAlpha = 0.8;
        ctx.fillStyle = bgColor;
        ctx.fillRect(0, 0, canvas.width, canvas.height);

        ctx.globalAlpha = 1;
        ctx.fillStyle = fgColor;
        for (const [x, y] of pos) {
            ctx.fillRect(x * cellSize, y * cellSize, cellSize, cellSize);
        }
    });
});