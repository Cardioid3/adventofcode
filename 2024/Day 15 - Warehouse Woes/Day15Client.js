dayBody.on('dayLoaded', () => {
    const stepper = new StepButton($('#stepContainer'), timer);
    socket.on('nextMove', (resolve) => {
        stepper.setFunction(resolve);
    });

    let freePlay = false;
    const freePlayToggle = $('#freePlay');
    freePlayToggle.on('change', () => {
        freePlay = freePlayToggle.prop('checked');
        dayBody.toggleClass('freePlay', freePlay);
        socket.emit('fpToggle', day.sessionId, freePlay);
        // Stop execution if free play is enabled
        if (freePlay) { stepper.resolve(); }
    });

    const grid = $('#day15grid');
    const fontSize = $('#fontSize');
    grid.css('font-size', fontSize.val());
    fontSize.on('change', () => {
        grid.css('font-size', fontSize.val());
    })

    $('#leftButton').on('click', fpSendDir.bind(null, 0, -1));
    $('#upButton').on('click', fpSendDir.bind(null, -1, 0));
    $('#downButton').on('click', fpSendDir.bind(null, 1, 0));
    $('#rightButton').on('click', fpSendDir.bind(null, 0, 1));

    // Listen for grid updates
    let gridRows = [];
    socket.on('printRows', (rows) => {
        for (const [y, row] of rows) {
            while (y >= gridRows.length) {
                const rowElem = $('<p>', { id: `row${y}` });
                gridRows.push(rowElem);
                grid.append(rowElem);
            }
            gridRows[y].text(row);
        }
    });

    // Show the next and 2 previous directions from input file
    const dirList = $('#directionList');
    const dirBuffer = [];
    socket.on('nextDirection', (dirs) => {
        dirBuffer.push(...dirs);
        dirBuffer.splice(0, dirBuffer.length - 3);
        dirList.empty().append(...dirBuffer.map(d => $('<span>').text(d)));
    });

    // Empty grid on starting execution
    dayBody.on('dayStarted', () => {
        gridRows = [];
        grid.empty();
    });

    // Free play WASD control
    $(document.body).on('keydown', (ev) => {
        if (!freePlay || (ev.target.tagName == 'INPUT' && ev.target.type == 'text')) {
            return;
        }
        switch (ev.keyCode) {
            case 87: fpSendDir(-1, 0); break; // W
            case 65: fpSendDir(0, -1); break; // A
            case 83: fpSendDir(1, 0); break; // S
            case 68: fpSendDir(0, 1); break; // D
        }
    })

    function fpSendDir(dy, dx) {
        socket.emit('fpMove', day.sessionId, dy, dx);
        console.log(`direction sent: ${dy},${dx}`);
    }
});