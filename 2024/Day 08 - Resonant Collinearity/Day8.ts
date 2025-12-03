import { FileHandle } from "node:fs/promises";
import DayBase from "../modules/DayBase";

export default class Day8 extends DayBase {
    protected async run(input: FileHandle): Promise<any> {
        let antennaPtn = new RegExp(/[A-Za-z0-9]/g);

        // Get grid size
        let height = 0;
        let width = 0;
        for await (const line of this.readLines(input)) {
            if (width > 0 && width != line.length) {
                this.logError('Inconsistent line width');
            }
            height++;
            width = Math.max(0, line.length);
        }
        function inBounds(y: number, x: number): boolean {
            return y >= 0 && x >= 0 && y < height && x < width;
        }

        // Part 1: number of unique points the same distance on
        // either side of each pair of same-type antennas
        // Part 2: number of unique points collinear with each pair
        const antennas = new Map<string, number[][]>(); // type -> coordinates
        const antinodes1 = new Antinodes(); // y -> xs
        const antinodes2 = new Antinodes();

        let y = 0;
        for await (const line of this.readLines(input)) {
            for (let m of line.matchAll(antennaPtn)) {
                const type = m[0];
                const x = m.index;

                // If there are existing nodes of this type, calculate antinodes
                let ants: number[][] = antennas.get(type);
                if (!ants) {
                    ants = [];
                    antennas.set(type, ants);
                }
                for (const ant of ants) {
                    // Take the difference and add points along the line on either side
                    const dy = y - ant[0], dx = x - ant[1];

                    let i = 0, ny = y, nx = x;
                    do {
                        antinodes2.add(ny, nx);
                        if (i == 1) {
                            antinodes1.add(ny, nx);
                        }
                        i++;
                        ny += dy; nx += dx;
                    } while (inBounds(ny, nx));
                    i = 0; ny = ant[0]; nx = ant[1];
                    do {
                        antinodes2.add(ny, nx);
                        if (i == 1) {
                            antinodes1.add(ny, nx);
                        }
                        i++;
                        ny -= dy; nx -= dx;
                    } while (inBounds(ny, nx));
                }
                ants.push([y, x]);
            }

            y++;
			if (this.cancelling) { return 'Cancelled'; }
        }

        // Draw final grid
        y = 0;
        for await (const line of this.readLines(input)) {
            let rowNodes1 = antinodes1.map.get(y) ?? new Set<number>();
            let rowNodes2 = Array.from(antinodes2.map.get(y) ?? [])
                .sort((a,b) => a - b);
            let x = 0;
            for (let nx of rowNodes2) {
                // Draw non-antinode chars
                if (x < nx) {
                    this.log(line.substring(x, nx));
                }
                // Draw antinodes (red for those in both parts, yellow for Part 2-only)
                let char = line.charAt(nx);
                if (rowNodes1.has(nx)) {
                    this.log(char.replace('.', '#'), '--red');
                } else {
                    this.log(char.replace('.', '+'), '--yellow');
                }
                x = nx + 1;
            }
            // Draw remaining non-antinode chars
            this.logLine(line.substring(x));
            y++;
            if (this.cancelling) { return 'Cancelled'; }
        }

        // Count antinodes
        let numAntinodes1 = 0;
        for (y of antinodes1.map.keys()) {
            numAntinodes1 += antinodes1.map.get(y).size;
        }
        let numAntinodes2 = 0;
        for (y of antinodes2.map.keys()) {
            numAntinodes2 += antinodes2.map.get(y).size;
        }

        this.logLine(`Number of antinodes at double distance: ${numAntinodes1}`);
        this.logLine(`Number of antinodes along lines: ${numAntinodes2}`);
    }
};

class Antinodes {
    map: Map<number, Set<number>>;
    constructor() {
        this.map = new Map<number, Set<number>>();
    }

    add(y: number, x: number) {
        if (!this.map.has(y)) {
            this.map.set(y, new Set<number>([x]));
        } else {
            this.map.get(y).add(x);
        }
    }
}