import { FileHandle, open } from 'node:fs/promises';
import { Interface } from 'node:readline';
import { Server, Socket } from 'socket.io';
import { DayData } from './DayData';

export default abstract class DayBase {
    public readonly data: DayData;
    private readonly io: Server;
    private readonly socket: Socket;
    private readonly sessionId: string;
    public running: boolean = false;
    public cancelling: boolean = false;
    public stepping: boolean = false;

    constructor(data: DayData, io: Server, socket: Socket, sessionId: string) {
        this.data = data;
        this.io = io;
        this.socket = socket;
        this.sessionId = sessionId;
        this.init();
    }

    protected init() { }
    protected abstract run(input: FileHandle): Promise<any>;

    public start(inputFile: string) {
        if (!this.running) {
            setTimeout(this.runWrapper.bind(this, inputFile), 0);
        }
    }

    private async runWrapper(inputFile: string) {
        let err = null;
        let input: FileHandle = null;
        try {
            this.running = true;
            this.logHeader();
            input = await open(inputFile, 'r');
            err = await this.run(input);

        } catch (e) {
            console.error(e);
            if (e instanceof Error) {
                err = `${e.name}: ${e.message}`;
            } else {
                err = e;
            }

        } finally {
            if (input !== null) {
                await input.close();
            }

            this.running = false;
            this.cancelling = false;
            this.send('finished', err);
            console.log(`Finished day ${this.data.number}`
                + (err ? (' - ' + err) : ''));
        }
    }

    protected readFile(file: FileHandle): Promise<string> {
        return file.readFile({ encoding: 'utf-8' });
    }

    protected readLines(file: FileHandle): Interface {
        return file.readLines({ encoding: 'utf-8', start: 0, autoClose: false });
    }

    protected lineIterator(file: FileHandle): StringIterator {
        const it = this.readLines(file)[Symbol.asyncIterator]();
        return new StringIterator(it);
    }

    private logHeader() {
        this.logLine(`*** Day ${this.data.number}: ${this.data.name} ***`, '--yellow')
        this.logLine();
    }

    protected send(command: string, ...args: any[]) {
        this.io.to(this.sessionId).emit(command, ...args);
    }

    protected async sendWait(command: string, ...args: any[]): Promise<any> {
        console.log(`waiting (${command})...`);
        await this.io.to(this.sessionId).timeout(600_000).emitWithAck(command, ...args);
        console.log(`resuming (${command})`);
    }

    protected addListener(command: string, callback: (...args: any[]) => void) {
        this.socket.on(command, (sid: string, ...args: any[]) => {
            if (sid === this.sessionId) {
                callback(...args);
            }
        });
    }

    protected addStepToggle() {
        this.socket.on('toggleStep', (sid: string, step: boolean) => {
            if (sid === this.sessionId) {
                this.stepping = step;
                console.log(`Session ${sid}: step ${this.stepping}`);
            }
        });
    }

    protected log(text: string, color: string | null = null) {
        this.send('log', {
            text: text,
            color: color
        });
    }

    protected logLine(text: string = '', color: string | null = null) {
        this.send('log', {
            text: text,
            color: color,
            newLine: true
        });
    }

    protected logError(text: string) {
        this.send('logError', text);
    }

    protected progressMax(id: string, max: number) {
        this.send('progressMax', id, max);
    }

    protected progress(id: string, value: number) {
        this.send('progress', id, value);
    }

    protected async wait(ms: number) {
        await (t => new Promise(resolve => setTimeout(resolve, t)))(ms);
    }
}

class StringIterator {
    private it: AsyncIterator<string>;
    constructor(it: AsyncIterator<string>) {
        this.it = it;
    }

    async next(): Promise<string | null> {
        const res = await this.it.next();
        if (res.done)
            return null;
        return res.value;
    }
}