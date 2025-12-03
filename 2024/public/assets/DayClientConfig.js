'use strict';

const socket = io();

const logger = new Logger($('#log'));
const dayBody = $('#dayBody');

const inputName = $('#inputName');
const inputFile = $('#inputFile');
const startBtn = new ButtonHelper($('#start'), 'Run', 'Starting...');
const stopBtn = new ButtonHelper($('#stop'), 'Stop', 'Stopping...');
const timer = new TimerHelper($('#timer'));

// UI listeners
startBtn.onClick(startDay);
stopBtn.onClick(stopDay);
inputName.on('keypress', (ev) => {
    if (ev.keyCode == 13) { // Enter
        startDay();
    }
});

// Socket listeners
socket.on('finished', (err) => {
    if (err !== null) {
        logger.logClass('error', err);
    } else {
        logger.logClass('message', 'Done!');
    }

    startBtn.enable();
    stopBtn.disable();
    timer.pause();
});

socket.on('log', logger.log.bind(logger));
socket.on('logError', logger.logClass.bind(logger, 'error'));

// Init
socket.emit('setDay', day, (err, res) => {
    if (err) {
        logger.logClass('error', err);
        return;
    }

    startBtn.enable();
    day.sessionId = res.sessionId;
    dayBody.trigger('dayLoaded');
});
    
function startDay() {
    startBtn.busy();

    //const inputType = $('input[type=radio][name=inputType]:checked').val();
    //const input = inputType == 'upload' ? inputFile.prop('files')[0] : inputName.val();
    const input = inputName.val();

    socket.emit('start', input, (err, res) => {
        if (err) {
            logger.logClass('error', err);
            startBtn.toggle(!(res && res.disable));
            return;
        }

        startBtn.disable();
        stopBtn.enable();
        timer.reset();
        timer.start();
        logger.empty();
        dayBody.trigger('dayStarted');
    });
}

function stopDay() {
    stopBtn.busy();

    socket.emit('stop', (err, res) => {
        if (err) {
            logger.logClass('error', err);
            stopBtn.toggle(!(res && res.disable));
            return;
        }
        // only reenable buttons on receiving 'finished' event
    });

    dayBody.trigger('dayStopping');
}
