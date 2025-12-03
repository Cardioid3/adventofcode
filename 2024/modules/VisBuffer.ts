interface VisBufferOptions<T> {
    sendThreshold?: number;
    keepItems?: number;
    init?: T[]
};

export interface IVisBuffer {
    send: () => void;
}

export default class VisBuffer<T> implements IVisBuffer {
    private readonly buffer: Array<T> = [];

    private readonly sendFunction: Function;
    private readonly sendThreshold: number;
    private readonly keepItems: number;

    constructor(sendFunction: Function, {
        sendThreshold = 50,
        keepItems = 0,
        init = []
    }: VisBufferOptions<T> = {}) {
        this.sendFunction = sendFunction;
        this.sendThreshold = sendThreshold;
        this.keepItems = keepItems;
        this.push(...init);
    }

    push(...items: T[]) {
        if (items.length > 0) {
            this.buffer.push(...items);
            if (this.buffer.length >= this.sendThreshold) {
                this.send();
            }
        }
    }

    send() {
        if (this.buffer.length > this.keepItems) {
            this.sendFunction(this.buffer);
            this.buffer.splice(0, this.buffer.length - this.keepItems);
        }
    }
}

export class VisMapBuffer<TKey, T> implements IVisBuffer {
    private readonly buffer = new Map<TKey, T>();
    private size = 0;

    private readonly sendFunction: Function;
    private readonly sendThreshold: number;
    private readonly keepItems: number;

    constructor(sendFunction: Function, {
        sendThreshold = 50,
    }: VisBufferOptions<T> = {}) {
        this.sendFunction = sendFunction;
        this.sendThreshold = sendThreshold;
    }

    push(key: TKey, item: T) {
        this.buffer.set(key, item);
        this.size++;
        if (this.size >= this.sendThreshold) {
            this.send();
        }
    }

    pushItems(items: Map<TKey, T>) {
        items.forEach((v, k) => this.buffer.set(k, v));
        this.size += items.size;
        if (this.size >= this.sendThreshold) {
            this.send();
        }
    }

    send() {
        if (this.size > 0) {
            // Send as key-value pairs since json doesn't support Maps
            this.sendFunction([...this.buffer]);
            this.buffer.clear();
        }
    }
}