import { FileHandle } from "node:fs/promises";
import DayBase from "../modules/DayBase";
import { default as VisBuffer, IVisBuffer, VisMapBuffer } from "../modules/VisBuffer";

export default class Day15 extends DayBase {
    private freePlay = false;
    private wh1: Warehouse = null;
    private wh2: Warehouse2 = null;
    private visRowBuffer: VisMapBuffer<number, string> = null;

    protected init() {
        this.addStepToggle();
        this.addListener('fpToggle', (v) => {
            this.freePlay = v;
            console.log(`Free play ${v ? 'on' : 'off'}`);
        })
        this.addListener('fpMove', (dy, dx) => {
            if (!this.freePlay || this.wh2 === null || this.visRowBuffer === null)
                return;
            const changedRows = this.wh2.move(dy, dx);
            if (changedRows !== null) {
                this.visRowBuffer.pushItems(new Map<number, string>(
                    [...changedRows].map(y => [y, this.wh2.rowToString(y)])));
                this.visRowBuffer.send();
            }
        });
    }

    protected async run(input: FileHandle): Promise<any> {
        // Part 1: final box positions in sokoban game
        this.wh1 = new Warehouse();
        // Part 2: final box positions in double-wide warehouse
        this.wh2 = new Warehouse2();

        this.visRowBuffer = new VisMapBuffer<number, string>(
            this.send.bind(this, 'printRows'), { 'sendThreshold': 50 });
        const visDirBuffer = new VisBuffer<string>(
            this.send.bind(this, 'nextDirection'), { 'sendThreshold': 50 });
        const buffers: IVisBuffer[] = [this.visRowBuffer, visDirBuffer];

        // Parse grid (run until empty line in input)
        const lineIt = this.lineIterator(input);
        let line: string;
        let y = 0;
        while (line = await lineIt.next()) {
            const row: Cell[] = line.split('').map(c => CellChars[c]);
            this.wh1.addRow(row);
            this.wh2.addRow(row.flatMap(c => doubleCells.get(c)));

            // Find start position
            const sx = line.indexOf('@');
            if (sx >= 0) {
                this.wh1.setPos(y, sx);
                this.wh2.setPos(y, 2 * sx);
            }
            this.visRowBuffer.push(y, this.wh2.rowToString(y));

            y++;
            if (this.cancelling) { return 'Cancelled'; }
        }

        // Follow movement instructions
        let i = 0;
        while (line = await lineIt.next()) {
            for (const char of line.split('')) {
                visDirBuffer.push(char);
                await this.step(buffers);
                if (this.freePlay) { return 'Free play enabled'; }

                // Send changed rows for Part 2 to frontend
                const [dy, dx] = directions.get(char);
                this.wh1.move(dy, dx);
                const changedRows = this.wh2.move(dy, dx);
                if (changedRows !== null) {
                    this.visRowBuffer.pushItems(new Map<number, string>(
                        [...changedRows].map(y => [y, this.wh2.rowToString(y)])));
                }

                if (this.cancelling) { return 'Cancelled'; }
            }
        }
        buffers.forEach(b => b.send());

        this.logLine(`Final situation 1:`);
        this.showGrid(this.wh1);
        this.logLine(`GPS sum 1: ${this.wh1.getGPS()}`);
        this.logLine(`GPS sum 2: ${this.wh2.getGPS()}`);
    }

    async step(buffers: IVisBuffer[]) {
        if ((this.stepping || this.freePlay) && !this.cancelling) {
            buffers.forEach(b => b.send());
            if (!this.freePlay) {
                await this.sendWait('nextMove');
            }
        }
    }

    showGrid(wh: Warehouse) {
        for (let y = 0; y < wh.height; y++) {
            this.logLine(wh.rowToString(y));
        }
    }
};

class Warehouse {
    protected grid: Cell[][] = [];
    height = 0;
    width = 0;
    robotY = null;
    robotX = null;

    addRow(row: Cell[]) {
        this.grid.push(row);
        this.height++;
        this.width = Math.max(this.width, row.length);
    }

    setPos(y: number, x: number) {
        this.robotY = y;
        this.robotX = x;
    }

    move(dy: number, dx: number): Set<number> {
        const ny = this.robotY + dy, nx = this.robotX + dx;
        switch (this.grid[ny][nx]) {
            case Cell.Space:
                // Move freely
                this.robotY = ny;
                this.robotX = nx;
                return new Set<number>([ny - dy, ny]);
            case Cell.Wall:
                // No move
                return null;
            default:
                // Try to move boxes
                let changedRows: Set<number>;
                if (changedRows = this.tryPush(ny, nx, dy, dx)) {
                    this.robotY = ny;
                    this.robotX = nx;
                    changedRows.add(ny - dy);
                    return changedRows;
                }
                return null;
        }
    }

    protected tryPush(y: number, x: number, dy: number, dx: number): Set<number> {
        const sy = y, sx = x;
        // Move in direction & find the first non-box
        while (this.grid[y][x] == Cell.Box) {
            y += dy; x += dx;
        }
        // Move boxes if the next cell is a space, not a wall
        if (this.grid[y][x] == Cell.Space) {
            this.grid[y][x] = Cell.Box;
            this.grid[sy][sx] = Cell.Space;
            return new Set<number>([y, sy]);
        }
        // Can't move
        return null;
    }

    getGPS(): number {
        // Sum of (100 * y + x) for all boxes
        let gps = 0;
        let y = 0;
        for (const row of this.grid) {
            let x = 0;
            for (const cell of row) {
                if (cell === Cell.Box || cell === Cell.BoxL) {
                    gps += 100 * y + x;
                }
                x++;
            }
            y++;
        }
        return gps;
    }

    rowToString(y: number): string {
        const row = this.grid[y].map(c => CellChars[c]);
        // Put robot location in
        if (y == this.robotY) {
            row[this.robotX] = '@';
        }
        return row.join('');
    }
}

class Warehouse2 extends Warehouse {
    protected tryPush(y: number, x: number, dy: number, dx: number): Set<number> {
        // Find left cell of this block
        if (this.grid[y][x] == Cell.BoxR) {
            x--;
        }
        // Keep track of affected boxes & move them if push succeeds
        const boxesToPush = [];
        let canPush: boolean;

        if (dy === 0) {
            canPush = this.tryPushDoubleBoxHorizontal(y, x, dx, boxesToPush)
        } else {
            canPush = this.tryPushDoubleBoxVertical(y, x, dy, boxesToPush)
        }

        if (canPush) {
            // Make sure to move the furthest boxes first so they don't overwrite each other
            if (dy < 0) {
                boxesToPush.sort((a, b) => a[0] - b[0]);
            }
            else if (dy > 0) {
                boxesToPush.sort((a, b) => -a[0] + b[0]);
            }
            else {
                boxesToPush.reverse();
            }
            for (const [by, bx] of boxesToPush) {
                this.grid[by][bx] = Cell.Space;
                this.grid[by][bx + 1] = Cell.Space;
                this.grid[by + dy][bx + dx] = Cell.BoxL;
                this.grid[by + dy][bx + dx + 1] = Cell.BoxR;
            }
            return new Set<number>(boxesToPush.flatMap(b => [b[0], b[0] + dy]));
        }
        // Can't move
        return null;
    }

    private tryPushDoubleBoxHorizontal(y: number, x: number, dx: number, boxesToPush: Array<[number, number]>): boolean {
        boxesToPush.push([y, x]);
        // Check next cell over
        const nx = dx > 0 ? x + 2 : x - 1;
        switch (this.grid[y][nx]) {
            case Cell.Space:
                return true;
            case Cell.BoxL:
                return this.tryPushDoubleBoxHorizontal(y, nx, dx, boxesToPush);
            case Cell.BoxR:
                return this.tryPushDoubleBoxHorizontal(y, nx - 1, dx, boxesToPush);
            default:
                return false;
        }
    }

    private tryPushDoubleBoxVertical(y: number, x: number, dy: number, boxesToPush: Array<[number, number]>): boolean {
        boxesToPush.push([y, x]);
        // Check both cells above or below
        const ny = y + dy;
        switch (this.grid[ny][x]) {
            case Cell.Space:
                break;
            case Cell.BoxL:
                if (!this.tryPushDoubleBoxVertical(ny, x, dy, boxesToPush))
                    return false;
                break;
            case Cell.BoxR:
                if (!this.tryPushDoubleBoxVertical(ny, x - 1, dy, boxesToPush))
                    return false;
                break;
            default:
                return false;
        }
        switch (this.grid[ny][x + 1]) {
            case Cell.Space:
            case Cell.BoxR: // block already checked through left cell
                return true;
            case Cell.BoxL:
                return this.tryPushDoubleBoxVertical(ny, x + 1, dy, boxesToPush);
            default:
                return false;
        }
    }
}

enum Cell {
    Wall,
    Space,
    Box,
    BoxL,
    BoxR
}

enum CellChars {
    // Replace the robot ('@') by a space (and declare '.'
    // afterwards so it returns that when going in reverse)
    '#' = Cell.Wall,
    '@' = Cell.Space,
    '.' = Cell.Space,
    'O' = Cell.Box,
    '[' = Cell.BoxL,
    ']' = Cell.BoxR
}

const directions = new Map<string, [number, number]>([
    ['^', [-1, 0]],
    ['>', [0, 1]],
    ['v', [1, 0]],
    ['<', [0, -1]]
]);

const doubleCells = new Map<Cell, Cell[]>([
    [Cell.Wall, [Cell.Wall, Cell.Wall]],
    [Cell.Space, [Cell.Space, Cell.Space]],
    [Cell.Box, [Cell.BoxL, Cell.BoxR]]
]);