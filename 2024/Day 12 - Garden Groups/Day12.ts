import { FileHandle } from "node:fs/promises";
import DayBase from "../modules/DayBase";

export default class Day12 extends DayBase {
    protected async run(input: FileHandle): Promise<any> {
        // Part 1: product of area and perimeter of each region
        // Part 2: product of area and number of edges of each region
        let allRegions: Region[] = [];

        // Create empty regions for new garden types, and keep track of the perimeter
        // and edges when adding plots based on the plots above and to the left
        let prevRowRegions: Region[] = []; // x => region
        let y = 0;
        for await (const line of this.readLines(input)) {
            const rowRegions: Region[] = [];

            let regionLeft: Region = null;
            let x = 0;
            for (const type of line.split('')) {
                let region: Region;

                let regionAbove = prevRowRegions[x]?.target;
                if (regionAbove?.type === type && regionLeft?.type === type) {
                    if (regionAbove !== regionLeft) {
                        // Matching disjoint regions on both sides; merge
                        regionAbove.mergeInto(regionLeft);
                    }
                    // Continue region from both sides, no change in perimeter
                    region = regionLeft;
                    region.area++;
                    region.edgeData.update(y, x, true);
                }
                else if (regionAbove?.type === type) {
                    // Continue region from above, adding 2 to perimeter
                    region = regionAbove;
                    region.area++;
                    region.peri += 2;
                    region.edgeData.update(y, x, false);
                }
                else if (regionLeft?.type === type) {
                    // Continue region from the left, adding 2 to perimeter
                    region = regionLeft;
                    region.area++;
                    region.peri += 2;
                    region.edgeData.update(y, x, true);
                } else {
                    // New region
                    region = new Region(type);
                    allRegions.push(region);
                    region.edgeData.update(y, x, false);
                }

                rowRegions.push(region);
                regionLeft = region;
                x++;
            }

            prevRowRegions = rowRegions;
            y++;
            if (this.cancelling) { return 'Cancelled'; }
        }

        // Remove duplicate regions & calculate sum of products of area and peri
        allRegions = allRegions.filter(r => !r.merged);
        this.logLine('Regions:');
        this.printRegions(allRegions);

        const fencePrice1 = allRegions.reduce((total, r) => total + r.area * r.peri, 0);
        const fencePrice2 = allRegions.reduce((total, r) => total + r.area * r.edges, 0);
        this.logLine(`Total fence price using perimeter: ${fencePrice1}`);
        this.logLine(`Total fence price using number of sides: ${fencePrice2}`);
    }

    printRegions(regions: Region[]) {
        regions.forEach(r => this.logLine(`- ${r.type} (area ${r.area}, peri ${r.peri}, edges ${r.edges})`));
    }    
};

class Region {
    type: string;
    // Start with 1 block
    area = 1;
    peri = 4;
    edgeData = new EdgeData();

    // Link to the other region in case of a merge
    private _redirect: Region = null;

    constructor(type: string) {
        this.type = type;
    }

    get merged(): boolean {
        return this._redirect !== null;
    }

    get target(): Region {
        let t = this as Region;
        while (t._redirect)
            t = t._redirect;
        return t;
    }

    get edges(): number {
        return this.edgeData.edges;
    }

    mergeInto(other: Region) {
        if (this.merged || other.merged) {
            throw new Error();
        }
        other.area += this.area;
        other.peri += this.peri;
        this.edgeData.mergeInto(other.edgeData);

        this._redirect = other;
        this.area = NaN;
        this.peri = NaN;
        this.edgeData = null;
    }
}

class EdgeData {
    edges = 0;
    private currentRow: number = -1;
    private currentRowSpans: Array<[number, number]> = [];
    private lastRowLeftEdges: Set<number>;
    private lastRowRightEdges: Set<number>;

    update(y: number, x: number, fromLeft: boolean) {
        while (y > this.currentRow) {
            this.nextRow();
        }

        if (fromLeft) {
            // Extend the last span of this row to the right
            const span = this.currentRowSpans[this.currentRowSpans.length - 1];
            if (this.lastRowRightEdges.has(span[1])) {
                // No longer aligned with edge on previous row; gain two edges
                this.edges += 2;
            }
            if (this.lastRowRightEdges.has(x)) {
                // Now aligned with edge on previous row; lose two edges
                this.edges -= 2;
            }
            span[1] = x;
        } else {
            // Add new span
            this.currentRowSpans.push([x, x]);
            // Gain edges if not aligned with edges on previous row
            // (if there is no previous row, add the initial 4 edges)
            if (!this.lastRowLeftEdges.has(x)) {
                this.edges += 2;
            }
            if (!this.lastRowRightEdges.has(x)) {
                this.edges += 2;
            }
        }
    }

    mergeInto(other: EdgeData) {
        while (this.currentRow < other.currentRow)
            this.nextRow();
        while (this.currentRow > other.currentRow)
            other.nextRow();

        // The two regions are disjoint at this point, so sum edges and concat spans
        other.edges += this.edges;
        this.lastRowLeftEdges.forEach(v => other.lastRowLeftEdges.add(v));
        this.lastRowRightEdges.forEach(v => other.lastRowRightEdges.add(v));
        other.currentRowSpans.push(...this.currentRowSpans);
        other.currentRowSpans.sort((a, b) => a[0] - b[0]);
    }

    private nextRow() {
        this.lastRowLeftEdges = new Set<number>(this.currentRowSpans.map(s => s[0]));
        this.lastRowRightEdges = new Set<number>(this.currentRowSpans.map(s => s[1]));
        this.currentRowSpans = [];
        this.currentRow++;
    }
}