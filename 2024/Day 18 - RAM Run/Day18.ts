import { FileHandle } from "node:fs/promises";
import DayBase from "../modules/DayBase";
import { popMin } from "../modules/GlobalHelpers";

export default class Day18 extends DayBase {
    protected async run(input: FileHandle): Promise<any> {
        // Detect example input
        const isExample = (await this.lineIterator(input).next()) == '5,4';
        const height = isExample ? 7 : 71;
        const width = isExample ? 7 : 71;

        // Part 2: find the first byte that makes a path to the end impossible
        // Do this part first since it can be done while parsing the falling bytes
        const grid = new ByteGrid(height, width);
        const bytePtn = new RegExp(/^(\d+),(\d+)$/);
        for await (const line of this.readLines(input)) {
            const m = bytePtn.exec(line);
            if (!m) {
                return `Failed byte match: ${line}`;
            }
            const y = parseInt(m[2]), x = parseInt(m[1]);
            // Drop byte; check for & print Part 2 answer
            if (grid.addByte(y, x)) {
                this.logLine(`First byte that blocks a path: ${x},${y} (after ${grid.numFallen} bytes)`);
                for (const row of grid.print()) {
                    this.logLine(row);
                }
            }
            if (grid.numFallen % 100 == 0) {
                await this.wait(1);
                if (this.cancelling) { return 'Cancelled'; }
            }
        }

        // Part 1: find the shortest path that is safe from the first 1024 bytes
        const numBytes = isExample ? 12 : 1024;
        this.logLine();
        this.logLine(`Finding shortest path after ${numBytes} bytes...`);

        let cost = await this.astar(grid, numBytes);
        if (this.cancelling) { return 'Cancelled'; }
        this.logLine(cost === null ? 'No path found' : `Shortest path length: ${cost}`);
    }

    async astar(grid: ByteGrid, fixedTime: number = null): Promise<number> {
        const startY = 0, startX = 0;
        const endY = grid.height - 1, endX = grid.width - 1;
        // Don't increment time if a fixed moment in time is given
        // (I kept this function general as I expected Part 2 to be a dynamic
        //  pathfinding problem where you move through the grid as bytes
        //  are falling, so it should work for that too by passing null)
        const dt = fixedTime === null ? 1 : 0;

        const openSet = [{
            y: startY,
            x: startX,
            t: fixedTime ?? 0,
            steps: 0,
            heur: manhattan(startY, startX, endY, endX)
        } as Path];
        const minStepsToPoint = new Map<number, number>([
            [grid.index(startY, startX), 0]
        ]);

        let iters = 0;
        while (openSet.length > 0) {
            const path = popMin(openSet, p => p.heur);
            if (path.y === endY && path.x === endX) {
                // Done
                return path.steps;
            }

            if (++iters % 1000 === 0) {
                this.logLine(`Iteration ${iters} (lowest heur: ${path.heur}, open set size: ${openSet.length})`);
                await this.wait(1);
                if (this.cancelling) { return null; }
            }

            // Go in each direction & add new paths
            for (const [dy, dx] of nb4) {
                const y = path.y + dy, x = path.x + dx;
                if (!grid.isSafe(y, x, path.t))
                    continue;

                const idx = grid.index(y, x);
                const steps = path.steps + 1;
                if (minStepsToPoint.get(idx) <= steps)
                    // Already a better path to this cell found
                    continue;

                openSet.push({
                    y: y,
                    x: x,
                    steps: steps,
                    t: path.t + dt,
                    heur: steps + manhattan(y, x, endY, endX)
                } as Path);
                minStepsToPoint.set(idx, steps);
            }
        }

        // No solution found
        return null;
    }
};

class ByteGrid {
    height: number;
    width: number;
    numFallen = 0;
    private fallTimes = new Map<number, number>(); // tile index => fall time
    private edgeMaps = new Map<number, number>(); // tile index => edge bitmap
    private edgePathFound = false;

    constructor(height: number, width: number) {
        this.height = height;
        this.width = width;
    }

    index(y: number, x: number): number {
        return y * this.width + x;
    }

    inBounds(y: number, x: number): boolean {
        return 0 <= y && y < this.height && 0 <= x && x < this.width;
    }

    addByte(y: number, x: number): boolean {
        if (!this.inBounds(y, x))
            throw new Error(`Byte ${y},${x} falls out of bounds`);

        const idx = this.index(y, x);
        if (this.fallTimes.has(idx))
            throw new Error(`Byte ${y},${x} is already corrupt`);

        this.fallTimes.set(idx, ++this.numFallen);

        // For Part 2: keep track of bytes connected to grid edges through their
        // 8-neighbours, to detect when the grid has been cut in two across the
        // diagonal (which makes a 4-connected path between the corners impossible)
        if (!this.edgePathFound) {
            let edgeMap = 0;
            if (y === 0 || x === this.width - 1) {
                // Top or right
                edgeMap |= 1;
            }
            if (y === this.height - 1 || x === 0) {
                // Left or bottom
                edgeMap |= 2;
            }

            // OR the edge bitmap with the byte's neighbours
            for (const [dy, dx] of nb8) {
                if (!this.inBounds(y + dy, x + dx))
                    continue;
                edgeMap |= this.edgeMaps.get(this.index(y + dy, x + dx)) ?? 0;
            }

            if (edgeMap === 3) {
                // Opposite edges have been connected; done
                this.edgePathFound = true;
                return true;
            }
            this.cascadeEdgeMap(y, x, edgeMap);
        }
        return false;
    }

    private cascadeEdgeMap(y: number, x: number, edgeMap: number) {
        // Recursively set the byte's 8-neighbours to this value
        this.edgeMaps.set(this.index(y, x), edgeMap);
        for (const [dy, dx] of nb8) {
            if (!this.inBounds(y + dy, x + dx))
                continue;
            const nbMap = this.edgeMaps.get(this.index(y + dy, x + dx));
            if (nbMap !== undefined && nbMap !== edgeMap) {
                this.cascadeEdgeMap(y + dy, x + dx, edgeMap);
            }
        }
    }

    isSafe(y: number, x: number, t: number): boolean {
        if (!this.inBounds(y, x))
            return false;
        const fallTime = this.fallTimes.get(this.index(y, x));
        return !fallTime || t < fallTime;
    }

    *print(): Generator<string> {
        // Add an out-of-bounds index to avoid
        // duplicating code for the final empty space
        const idxs = [...this.fallTimes.keys(), this.width * this.height]
            .sort((a, b) => a - b);

        let numRows = 0;
        let nextRowStart = this.width;
        let rowBuffer = '';
        let nextCharIdx = 0;
        for (const nextByteIdx of idxs) {
            while (nextByteIdx >= nextRowStart) {
                // Finish row with empty cells
                yield rowBuffer + '.'.repeat(nextRowStart - nextCharIdx);
                rowBuffer = '';
                nextCharIdx = nextRowStart;
                nextRowStart += this.width;
                numRows++;
                if (numRows >= this.height)
                    return;
            }
            // Print empty cells & next byte
            rowBuffer += '.'.repeat(nextByteIdx - nextCharIdx) + '#';
            nextCharIdx = nextByteIdx + 1;
        }
    }
}

type Path = {
    y: number,
    x: number,
    t: number
    steps: number,
    heur: number
}

const nb4: Array<[number, number]> = [[-1, 0], [0, 1], [1, 0], [0, -1]];
const nb8: Array<[number, number]> = [...nb4, [-1, -1], [-1, 1], [1, -1], [1, 1]];

function manhattan(y1: number, x1: number, y2: number, x2: number) {
    return Math.abs(y2 - y1) + Math.abs(x2 - x1);
}