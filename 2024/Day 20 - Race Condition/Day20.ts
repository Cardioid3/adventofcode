import { FileHandle } from "node:fs/promises";
import DayBase from "../modules/DayBase";
import { Counter } from "../modules/GlobalHelpers";

export default class Day20 extends DayBase {
    protected async run(input: FileHandle): Promise<any> {
        // Parse grid
        const grid: number[][] = [];
        let startY: number = -1, startX: number = -1;
        let endY: number = -1, endX: number = -1;
        for await (const line of this.readLines(input)) {
            // Add row & find start/end
            grid.push(line.split('').map(c => c == '#' ? WALL : 0));
            let idx = line.indexOf('S');
            if (idx >= 0) {
                startY = grid.length - 1;
                startX = idx;
            }
            idx = line.indexOf('E');
            if (idx >= 0) {
                endY = grid.length - 1;
                endX = idx;
            }
        }

        // Follow the path & store the distance from the start in the grid
        const path: Array<[number, number]> = [[startY, startX]];
        let y = startY, x = startX;
        let dy = 1, dx = 0;
        let dist = 0;
        while (y !== endY || x !== endX) {
            // Turn left & check each direction clockwise for a new non-wall cell
            [dy, dx] = [-dx, dy];
            let i = 0;
            while (i < 4 && grid[y + dy][x + dx] !== 0) {
                [dy, dx] = [dx, -dy];
                i++;
            }
            if (i >= 4) {
                throw new Error('No path to end found');
            }
            y += dy; x += dx;
            grid[y][x] = ++dist;
            path.push([y, x]);
        }

        // Part 1: number of shortcuts of distance 2 that skip at least 100 tiles
        // Part 2: number of shortcuts of distance 20 that skip at least 100 tiles
        let minSkipped = 100;
        if (grid.length === 15) {
            // Example input
            minSkipped = 2;
        }
        const skips1 = findShortcuts(grid, path, minSkipped, 2);
        const skips2 = findShortcuts(grid, path, minSkipped, 20);
        let totalSkips1 = 0;
        let totalSkips2 = 0;

        // Count totals & print result
        const skipSizes = [...new Set<number>(
            [...skips1.keys(), ...skips2.keys()])];
        skipSizes.sort((a, b) => a - b);
        for (const skipSize of skipSizes) {
            const count1 = skips1.get(skipSize);
            const count2 = skips2.get(skipSize);
            totalSkips1 += count1;
            totalSkips2 += count2;
            this.logLine(`Skips of size ${skipSize}: ${count1} / ${count2}`);
        }
        this.logLine();
        this.logLine(`Total number of 2-picosecond skips of at least ${minSkipped} steps: ${totalSkips1}`);
        this.logLine(`Total number of 20-picosecond skips of at least ${minSkipped} steps: ${totalSkips2}`);
    }
};

const WALL = -1;

function findShortcuts(grid: number[][], path: Array<[number, number]>, minSkipped: number, maxLength: number): Counter<number> { 
    const skips = new Counter<number>();
    // For each cell on the path, check the diamond
    // of cells with distance <= maxLength around it
    let dist = 0;
    for (const [py, px] of path) {
        const minY = Math.max(py - maxLength, 0);
        const maxY = Math.min(py + maxLength, grid.length - 1);
        for (let y = minY; y <= maxY; y++) {
            const row = grid[y];
            const dy = Math.abs(py - y);

            const minX = Math.max(px - maxLength + dy, 0);
            const maxDX = Math.min(px + maxLength - dy, row.length - 1);
            for (let x = minX; x <= maxDX; x++) {
                const cell = row[x];
                if (cell === WALL)
                    continue;
                const dx = Math.abs(px - x);

                const skipSize = (cell - dist) - (dy + dx);
                if (skipSize >= minSkipped) {
                    skips.add(skipSize);
                }
            }
        }
        dist++;
    }

    return skips;
}

function findShortcuts1(grid: number[][], minSkipped: number): Counter<number> {
    // Original code for Part 1, checking row-wise through the grid once

    // Find spaces through a wall that form a big enough skip
    // (track distance minus the physical distance of 2)
    const skips = new Counter<number>();
    let lastRow = null;
    let secondLastRow = null;
    for (const row of grid) {
        for (let i = 0; i < row.length; i++) {
            if (row[i] === WALL)
                continue;

            // Horizontal
            let skipSize: number;
            if (i >= 2 && row[i - 1] === WALL && row[i - 2] !== WALL) {
                skipSize = Math.abs(row[i] - row[i - 2]) - 2;
                if (skipSize >= minSkipped) {
                    skips.add(skipSize);
                }
            }

            // Diagonal
            if (lastRow === null)
                continue;
            if (i >= 1 && row[i - 1] === WALL
                && lastRow[i] === WALL && lastRow[i - 1] !== WALL) {
                skipSize = Math.abs(row[i] - lastRow[i - 1]) - 2;
                if (skipSize >= minSkipped) {
                    skips.add(skipSize);
                }
            }
            if (i < lastRow.length - 1 && row[i + 1] === WALL
                && lastRow[i] === WALL && lastRow[i + 1] !== WALL) {
                skipSize = Math.abs(row[i] - lastRow[i + 1]) - 2;
                if (skipSize >= minSkipped) {
                    skips.add(skipSize);
                }
            }

            // Vertical
            if (secondLastRow === null)
                continue;
            if (lastRow[i] === WALL && secondLastRow[i] !== WALL) {
                skipSize = Math.abs(row[i] - secondLastRow[i]) - 2;
                if (skipSize >= minSkipped) {
                    skips.add(skipSize);
                }
            }
        }
        secondLastRow = lastRow;
        lastRow = row;
    }
    return skips;
}
