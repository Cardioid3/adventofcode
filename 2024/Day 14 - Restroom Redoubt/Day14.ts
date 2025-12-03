import { FileHandle } from "node:fs/promises";
import DayBase from "../modules/DayBase";

export default class Day14 extends DayBase {
    private runInterval = 0;
    private startT = 0;
    private t = 0;
    private robots: Robot[] = [];
    private cf: ClumpFinder = null;

    protected init() {
        this.addStepToggle();
        this.addListener('runInterval', (v) => {
            const vn = parseInt(v);
            if (isNaN(vn) || vn < 0) {
                console.log(`Invalid speed: ${v}`);
                return;
            }
            this.runInterval = vn;
        });
        this.addListener('runTime', (v) => {
            const vn = parseInt(v);
            if (isNaN(vn) || vn < 0) {
                console.log(`Invalid time: ${v}`);
                return;
            }
            // Reset pattern finding to avoid checking duplicate times or ending early
            this.startT = vn;
            this.t = vn;
            this.cf?.reset();
            this.send('robotPos', this.t, this.robots.map(r => r.setTime(vn)));
        });
    }

    protected async run(input: FileHandle): Promise<any> {
        let width = 101;
        let height = 103;
        // Detect example input
        if (await this.lineIterator(input).next() === 'p=0,4 v=3,-3') {
            width = 11;
            height = 7;
        }
        this.send('gridSize', width, height);

        // Part 1: number of robots in each quadrant after 100 steps
        const numSteps = 100;
        const centreX = (width - 1) / 2;
        const centreY = (height - 1) / 2;
        const quads = [[0, 0], [0, 0]];

        // Parse robot paths
        const robotPtn = new RegExp(/^p=(\d+),(\d+) v=(-?\d+),(-?\d+)$/);
        this.robots = [];
        for await (const line of this.readLines(input)) {
            const m = robotPtn.exec(line);
            if (m === null)
                return `Failed robot match: ${line}`;
            const px = parseInt(m[1]), py = parseInt(m[2]);
            const vx = parseInt(m[3]), vy = parseInt(m[4]);
            this.robots.push(new Robot(px, py, vx, vy, width, height));

            // Find quadrant of final position
            const x = mod(px + vx * numSteps, width);
            const y = mod(py + vy * numSteps, height);
            if (x != centreX && y != centreY) {
                quads[x > centreX ? 1 : 0][y > centreY ? 1 : 0]++;
            }

			if (this.cancelling) { return 'Cancelled'; }
        }

        // Multiply number of robots in each quadrant
        let safety = 1;
        quads.forEach(q => q.forEach(n => safety *= n));
        this.logLine(`Safety factor after ${numSteps} steps: ${safety}`);

        // Part 2: number of steps until the robots form a Christmas tree
        // Find times where a lot of robots form horizontal or vertical lines,
        // and calculate the time when both happen
        this.cf = new ClumpFinder(width, height);

        // Send robot positions to frontend & step
        this.startT = 0;
        this.t = 0;
        let pos = this.robots.map(r => [r.x, r.y]);
        this.cf.checkPos(this.t, pos);
        this.send('robotPos', this.t, pos);

        while (!this.cf.found && !this.cancelling) {
            await this.step();
            this.t++;
            pos = this.robots.map(r => r.next());
            this.cf.checkPos(this.t, pos);
            this.send('robotPos', this.t, pos);

            if (this.t - this.startT >= this.cf.total) {
                return 'No pattern found';
            }
        }

        if (this.cancelling) { return 'Cancelled'; }

        // Pattern found; show at time
        const t = this.cf.getTime();
        this.logLine(`Pattern found for time: ${t}`);
        if (!this.stepping && t !== null) {
            this.t = t;
            pos = this.robots.map(r => r.setTime(t));
            this.send('robotPos', this.t, pos);
        }
    }

    async step() {
        if (this.cancelling) { return; }
        // Wait for step or run automatically
        if (!this.stepping && this.runInterval > 0) {
            await this.wait(this.runInterval);
        }
        // Check again in case stepping was enabled during the wait
        if (this.stepping) {
            await this.sendWait('nextStep');
        }
    }
};

class Robot {
    x: number;
    y: number;
    readonly px: number;
    readonly py: number;
    readonly vx: number;
    readonly vy: number;
    private readonly width: number;
    private readonly height: number;

    constructor(px: number, py: number, vx: number, vy: number, width: number, height: number) {
        this.x = px; this.y = py;
        this.px = px; this.py = py;
        this.vx = vx; this.vy = vy;
        this.width = width; this.height = height;
    }

    next(): [number, number] {
        this.x = mod(this.x + this.vx, this.width);
        this.y = mod(this.y + this.vy, this.height);
        return [this.x, this.y];
    }

    setTime(t: number): [number, number] {
        this.x = mod(this.px + t * this.vx, this.width);
        this.y = mod(this.py + t * this.vy, this.height);
        return [this.x, this.y];
    }
}

class ClumpFinder {
    readonly width: number;
    readonly height: number;
    readonly total: number;

    // Times (mod width) when robots form vertical lines
    private xFound = false;
    private xClumps = new Counter<number>();
    // Times (mod height) when robots form horizontal lines
    private yFound = false;
    private yClumps = new Counter<number>();
    private readonly clumpThreshold = 25; // robots in a line for a clump
    private readonly foundThreshold = 5; // clumps for a repeating pattern in time

    constructor(width: number, height: number) {
        this.width = width;
        this.height = height;
        // All paths repeat after t = width*height at most
        this.total = width * height;
    }

    get found(): boolean {
        return this.xFound && this.yFound;
    }

    reset() {
        this.xFound = false;
        this.xClumps = new Counter<number>();
        this.yFound = false;
        this.yClumps = new Counter<number>();
    }

    checkPos(t: number, pos: number[][]) {
        // Check for a clump (enough robots in a line);
        // mark found if enough times with a clump have been found
        if (!this.xFound) {
            // Vertical lines
            const xCoords = new Counter<number>();
            for (const [x, _] of pos) {
                xCoords.add(x, 1);
                if (xCoords.maxCount > this.clumpThreshold) {
                    this.xClumps.add(t % this.width, 1);
                    if (this.xClumps.maxCount > this.foundThreshold) {
                        this.xFound = true;
                    }
                    break;
                }
            }
        }
        if (!this.yFound) {
            // Horizontal lines
            const yCoords = new Counter<number>();
            for (const [_, y] of pos) {
                yCoords.add(y, 1);
                if (yCoords.maxCount > this.clumpThreshold) {
                    this.yClumps.add(t % this.height, 1);
                    if (this.yClumps.maxCount > this.foundThreshold) {
                        this.yFound = true;
                    }
                    break;
                }
            }
        }
    }

    getTime(): number {
        if (!this.found)
            return null;
        // Find the time value that is congruent to tx (mod width) and ty (mod height)
        const tx = this.xClumps.max;
        const ty = this.yClumps.max;

        let t = tx;
        while (t % this.height != ty) {
            t += this.width;
            if (t > this.total)
                return null;
        }
        return t;
    }
}

class Counter<T> extends Map<T, number> {
    max: T = null;
    maxCount = 0;

    get(key: T): number {
        return super.get(key) ?? 0;
    }

    add(key: T, value: number) {
        const count = this.get(key) + value;
        this.set(key, count);
        if (count > this.maxCount) {
            this.max = key;
            this.maxCount = count;
        }
    }
}

function mod(a, b) {
    return ((a % b) + b) % b;
}