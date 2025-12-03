import { FileHandle } from "node:fs/promises";
import DayBase from "../modules/DayBase";
import VisBuffer from '../modules/VisBuffer';

export default class Day4 extends DayBase {
    protected async run(input: FileHandle): Promise<any> {
        // Send grid size and contents to frontend
        let visWidth = 0;
        let visHeight = 0;
        let visDataBuffer = new VisBuffer<string>(
            this.send.bind(this, 'gridData'), { sendThreshold: 10 });
        for await (const line of this.readLines(input)) {
            visWidth = Math.max(visWidth, line.length);
            visHeight++;
            visDataBuffer.push(line);
        }
        visDataBuffer.send();
        this.send('gridSize', visHeight, visWidth);
        this.logLine(`Grid size: ${visHeight} x ${visWidth}`);

        // Part 1: number of occurrences of "xmas" in letter grid
        const text = "XMAS";
        let count1 = 0;

        const textRev = text.split('').reverse().join('');
        // Use lookahead to be able to find overlapping matches ("xmasamx")
        const horizPtn = new RegExp(`${text[0]}(?=${text.substring(1)})|${textRev[0]}(?=${textRev.substring(1)})`, 'g');

        // Part 2: number of "mas" crosses in letter grid
        let count2 = 0;

        let y = 0;
        let prevLinePoss: Array<PossibleMatch> = [];
        let visLineBuffer1 = new VisBuffer<[number, number, number, number]>(
            this.send.bind(this, 'drawLines', 1));
        let visLineBuffer2 = new VisBuffer<[number, number, number, number]>(
            this.send.bind(this, 'drawLines', 2));
        for await (const line of this.readLines(input)) {
            // Part 1 horizontal
            for (let m of line.matchAll(horizPtn)) {
                count1++;
                visLineBuffer1.push([y, m.index, y, m.index + text.length - 1]);
            }

            // Part 1 vertical & diagonal: find possible starts of words in any direction
            const linePoss: Array<PossibleMatch> = [];
            for (const x of this.indexOfAll(line, text[0])) {
                linePoss.push(new PossibleWordMatch(y, x, 0, text));
                // Only add diagonals if the whole word will be inside the grid bounds
                if (x - text.length + 1 >= 0) {
                    linePoss.push(new PossibleWordMatch(y, x, -1, text));
                }
                if (x + text.length - 1 < line.length) {
                    linePoss.push(new PossibleWordMatch(y, x, 1, text));
                }
            }
            for (const x of this.indexOfAll(line, textRev[0])) {
                linePoss.push(new PossibleWordMatch(y, x, 0, textRev));
                if (x - textRev.length + 1 >= 0) {
                    linePoss.push(new PossibleWordMatch(y, x, -1, textRev));
                }
                if (x + textRev.length - 1 < line.length) {
                    linePoss.push(new PossibleWordMatch(y, x, 1, textRev));
                }
            }

            // Part 2: find possible starts of Xs
            for (const m of line.matchAll(PossibleXMatch.xPtn)) {
                const x = m.index;
                linePoss.push(new PossibleXMatch(y, x, line[x], line[x + 2]));
            }

            // Check previous possible matches
            for (const pm of prevLinePoss) {
                switch (pm.checkNextLine(line)) {
                    case 0:
                        // Check again next line
                        linePoss.push(pm);
                        break;
                    case 1:
                        // Match complete
                        pm.part == 1 ? count1++ : count2++;
                        (pm.part == 1 ? visLineBuffer1 : visLineBuffer2)
                            .push(...pm.toLines());
                        break;
                }
            }

            if (this.cancelling) { return 'Cancelled'; }
            y++;
            prevLinePoss = linePoss;
        }

        visLineBuffer1.send();
        visLineBuffer2.send();

        this.logLine(`Total XMAS count: ${count1}`);
        this.logLine(`Total X-MAS count: ${count2}`);
    }

    protected *indexOfAll(str: string, query: string) {
        let offset = 0;
        while (true) {
            let index = str.indexOf(query);
            if (index < 0) {
                return;
            }
            yield offset + index;
            str = str.substring(index + 1);
            offset += index + 1;
        }        
    }
};

abstract class PossibleMatch {
    part: number;
    startY: number;
    startX: number;
    length: number = 1;

    constructor(part: number, startY: number, startX: number) {
        this.part = part;
        this.startY = startY;
        this.startX = startX;
    }

    abstract checkNextLine(line: string): number;
    abstract toLines(): Array<[number, number, number, number]>;
}

class PossibleWordMatch extends PossibleMatch {
    dx: number;
    text: string;

    constructor(startY: number, startX: number, dx: number, text: string) {
        super(1, startY, startX);
        this.dx = dx;
        this.text = text;
    }

    checkNextLine(line: string): number {
        const x = this.startX + this.dx * this.length;
        if (line[x] != this.text[this.length]) {
            // Wrong character: no match
            return -1;
        }

        // Still match: return whether or not the word is complete
        this.length++;
        return this.length == this.text.length ? 1 : 0;
    }

    toLines(): Array<[number, number, number, number]> {
        return [[
            this.startY,
            this.startX,
            this.startY + this.text.length - 1,
            this.startX + this.dx * (this.text.length - 1)
        ]];
    }
}

class PossibleXMatch extends PossibleMatch {
    topLeft: string;
    topRight: string;
    bottomLeft: string;
    bottomRight: string;

    static xPtn: RegExp = new RegExp(`[MS](?=.[MS])`, 'g');

    constructor(startY: number, startX: number, topLeft: string, topRight: string) {
        super(2, startY, startX);
        this.topLeft = topLeft; // M or S
        this.topRight = topRight; // M or S
        // Necessary values of lower corners for correct X-mas
        if (topLeft == topRight) {
            const letter = topLeft == 'M' ? 'S' : 'M';
            this.bottomLeft = letter;
            this.bottomRight = letter;
        } else {
            this.bottomLeft = topLeft;
            this.bottomRight = topRight;
        }
    }

    checkNextLine(line: string): number {
        // Centre must be 'A'
        if (this.length == 1 && line[this.startX + 1] != 'A') {
            return -1;
        }

        // Bottom corners must be the right combination of 'M' and 'S'
        if (this.length == 2 && (line[this.startX] != this.bottomLeft
            || line[this.startX + 2] != this.bottomRight)) {
            return -1;
        }

        // Still match: return whether or not the X is complete
        this.length++;
        return this.length == 3 ? 1 : 0;
    }

    toLines(): Array<[number, number, number, number]> {
        return [
            [this.startY, this.startX, this.startY + 2, this.startX + 2],
            [this.startY, this.startX + 2, this.startY + 2, this.startX]
        ];
    }
}
