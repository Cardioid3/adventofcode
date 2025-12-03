import { FileHandle } from "node:fs/promises";
import DayBase from "../modules/DayBase";

export default class Day10 extends DayBase {
    protected async run(input: FileHandle): Promise<any> {
        // Parse grid & find starting points (0 values)
        const grid = new Grid();
        const zeros: Array<number> = [];
        for await (const line of this.readLines(input)) {
            if (grid.width > 0 && grid.width != line.length) {
                this.logError('Inconsistent row width');
            }
            grid.addRow(line.split('').map(n => parseInt(n)));

            for (const m of line.matchAll(/0/g)) {
                // index = y * width + x
                zeros.push((grid.height - 1) * grid.width + m.index);
            };

			if (this.cancelling) { return 'Cancelled'; }
        }

        // Part 1: find the number of pairs of 0 and 9 that are reachable from each other
        let trailheadScore = 0;
        // Part 2: find the total number of distinct paths from 0s to 9s
        let trailheadRating = 0;

        // Find paths to a 9 from each starting point
        // Keep track of the number of ways to get to each intermediate value for Pt 2
        for (const startIdx of zeros) {
            let value = 0;
            let cells = new Map<number, number>([[startIdx, 1]]);
            while (value < 9) {
                value++;
                const newCells = new Map<number, number>();
                for (const [idx, count] of cells) {
                    for (const newIdx of grid.findNeighboursWithValue(idx, value)) {
                        const newCount = (newCells.get(newIdx) || 0) + count;
                        newCells.set(newIdx, newCount);
                    }
                }
                cells = newCells;
            }

            // Count number of 9s found & total number of paths to 9s from here
            let rating = 0;
            cells.forEach(x => rating += x);
            trailheadScore += cells.size;
            trailheadRating += rating;
            this.logLine(`Trailhead ${startIdx}: score ${cells.size}, rating ${rating}`);
        }

        this.logLine();
        this.logLine(`Total trailhead score: ${trailheadScore}`);
        this.logLine(`Total trailhead rating: ${trailheadRating}`);
    }
};

const nb4: Array<[number, number]> = [[1, 0], [0, 1], [-1, 0], [0, -1]];

class Grid {
    grid: number[][] = [];
    width: number = 0;
    height: number = 0;

    addRow(row: number[]) {
        this.width = Math.max(this.width, row.length);
        this.height++;
        this.grid.push(row);
    }

    *findNeighboursWithValue(idx: number, value: number): Generator<number> {
        const y = Math.floor(idx / this.width), x = idx % this.width;
        for (const [dy, dx] of nb4) {
            const ny = y + dy, nx = x + dx;
            if (ny >= 0 && ny < this.height && nx >= 0 && nx < this.width
                && this.grid[ny][nx] == value) {
                yield ny * this.width + nx;
            }
        }
    }
}