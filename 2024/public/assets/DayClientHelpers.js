class ButtonHelper {
    constructor(elem, text = null, busyText = null) {
        this.elem = elem;
        this.text = text || elem.text();
        this.busyText = busyText || (this.text + 'ing...');
    }

    onClick(callback) {
        this.elem.on('click', callback);
    }

    enable() {
        this.elem.prop('disabled', false);
        this.elem.removeClass('busy').text(this.text);
    }

    disable() {
        this.elem.prop('disabled', true);
        this.elem.removeClass('busy').text(this.text);
    }

    toggle(enable) {
        this.elem.prop('disabled', !enable);
        this.elem.removeClass('busy').text(this.text);
    }

    busy() {
        this.elem.prop('disabled', true);
        this.elem.addClass('busy').text(this.busyText);
    }
}

class TimerHelper {
    constructor(elem) {
        this.elem = elem;
        this.time = 0;
        this.interval = null;
    }

    start() {
        if (this.interval === null) {
            this.interval = setInterval(this.nextSecond.bind(this), 1000);
        }
    }

    pause() {
        if (this.interval !== null) {
            clearInterval(this.interval);
            this.interval = null;
        }
    }

    reset() {
        this.time = 0;
        this.print();
    }

    nextSecond() {
        this.time++;
        this.print();
    }

    print() {
        const min = Math.floor(this.time / 60);
        const sec = (this.time % 60).toString().padStart(2, '0');
        this.elem.text(`${min}:${sec}`);
    }
}

class Logger {
    #scrollTimeout;

    constructor(elem) {
        this.elem = elem;
        this.#scrollTimeout = null;
    }

    logClass(cls, text) {
        this.elem.append($('<p>', { 'class': cls + ' line', text: text }));
        this.scrollDown();
    }

    log(msg) {
        const text = typeof msg === 'string' ? msg : msg.text;
        let p = this.elem.children(':last-child:not(.line)');
        if (p.length == 0) {
            p = $('<p>').appendTo(this.elem);
        }
        if (msg.newLine) {
            p.addClass('line');
        }
        if (msg.color) {
            const color = msg.color.substring(0, 2) == '--'
                ? `var(${msg.color})` : msg.color;
            p.append($('<span>', { text: text }).css('color', color));
        } else {
            p.append(text);
        }
        this.scrollDown();
    }

    scrollDown() {
        if (!this.#scrollTimeout) {
            this.#scrollTimeout = setTimeout(_ => {
                this.elem.prop('scrollTop', this.elem.prop('scrollHeight'));
                this.#scrollTimeout = null;
            }, 100);
        }
        
    }

    empty() {
        this.elem.empty();
    }
}

class Progress {
    constructor(id, text = '', singular = null) {
        this.id = id;
        this.text = text;
        this.singular = singular || text.replace(/s$/, '');
        this.value = 0;
        this.max = null;

        this.elem = $('<label>');
        this.progress = $('<progress>');
        this.label = $('<span>');
        this.elem.append(this.progress, ' ', this.label);
        this.reset();

        socket.on('progressMax', this.setMax.bind(this));
        socket.on('progress', this.setValue.bind(this));
    }

    static create(text = '', id = null) {
        return (new Progress(text, id)).elem;
    }

    appendTo(elem) {
        elem.append(this.elem);
    }

    setMax(id, max) {
        if (id == this.id) {
            this.max = max;
            this.updateProgress();
            this.updateLabel();
        }
    }

    setValue(id, value) {
        if (id == this.id) {
            this.value = value;
            this.updateProgress();
            this.updateLabel();
        }
    }

    reset() {
        this.value = 0;
        this.updateProgress();
        this.updateLabel();
    }

    updateProgress() {
        this.progress.prop('value', this.max ? this.value : 0);
        this.progress.prop('max', this.max || 1);
    }

    updateLabel() {
        this.label.text(`${this.value} `
            + (this.max ? `/ ${this.max} ` : '')
            + ((this.max || this.value) == 1 ? this.singular : this.text));
    }
}

class StepButton {
    constructor(elem, timer = null) {
        this.elem = elem;
        this.timer = timer;

        this.toggler = $('<input>', { type: 'checkbox' }).addClass('stepToggle');
        this.toggler.on('change', this.toggleStep.bind(this));
        const label = $('<label>').append(this.toggler, ' Step');

        this.button = $('<button>', { type: 'button' })
            .text('Next').addClass('stepButton');
        this.button.prop('disabled', true);
        this.button.on('click', this.resolve.bind(this));
        this.elem.append(label, ' ', this.button);

        this.resolveFun = null;
        dayBody.on('dayStopping', this.resolve.bind(this));
        this.toggleStep();
    }

    toggleStep() {
        this.stepping = this.toggler.prop('checked');
        socket.emit('toggleStep', day.sessionId, this.stepping);
        if (!this.stepping) {
            this.resolve();
        }
    }

    setFunction(callback) {
        this.resolveFun = callback;
        this.timer?.pause();
        this.button.prop('disabled', false);
    }

    resolve() {
        if (this.resolveFun != null) {
            this.resolveFun();
            this.resolveFun = null;
            this.timer?.start();
        }
        this.button.prop('disabled', true);
    }
}