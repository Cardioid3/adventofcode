import { FileHandle } from "node:fs/promises";
import DayBase from "../modules/DayBase";
import { indexOfAll } from "../modules/GlobalHelpers";

export default class Day25 extends DayBase {
    protected async run(input: FileHandle): Promise<any> {
        const lineIt = this.lineIterator(input);

        // Parse locks and keys into a tree structure
        // based on pin heights from left to right
        const keyTree = new PinTree();
        const lockTree = new PinTree();

        const filled = new RegExp(/^#+$/);
        let line: string;
        let iters = 0;
        while (line = await lineIt.next()) {
            if (++iters % 50 === 0) {
                await this.wait(1);
                if (this.cancelling) { return 'Cancelled'; }
            }

            // Count pin heights
            const isLock = line[0] === '#';
            let pins: number[] = new Array(line.length).fill(0);
            // Skip the last row (all # or .)
            line = await lineIt.next();
            let nextLine: string;
            while (nextLine = await lineIt.next()) {
                for (let x of indexOfAll(line, '#')) {
                    pins[x]++;
                }
                line = nextLine;
            }

            // Place the key or lock into the tree
            let tree = isLock ? lockTree : keyTree;
            tree.count++;
            for (const v of pins) {
                tree = tree.branch(v);
                tree.count++;
            }
            tree.leaf = true;
        }
        this.logLine(`Found ${lockTree.count} locks and ${keyTree.count} keys`);

        // Part 1: number of lock/key matches
        let matches = lockTree.countMatches(keyTree, 5);
        this.logLine(`Number of matching locks and keys: ${matches}`);
    }
};

class PinTree extends Map<number, PinTree> {
    leaf = false;
    count = 0;

    branch(pinValue: number): PinTree {
        // Get or create a branch
        let branch = this.get(pinValue);
        if (branch === undefined) {
            branch = new PinTree();
            this.set(pinValue, branch);
        }
        return branch;
    }

    countMatches(other: PinTree, maxValue: 5): number {
        if (this.leaf || other.leaf) {
            return this.count * other.count;
        }
        // Compare branches recursively until a pin sum exceeds the limit
        let count = 0;
        for (const [v1, thisBranch] of this) {
            for (const [v2, otherBranch] of other) {
                if (v1 + v2 <= maxValue) {
                    count += thisBranch.countMatches(otherBranch, maxValue);
                }
            }
        }
        return count;
    }
}