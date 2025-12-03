import { FileHandle } from "node:fs/promises";
import DayBase from "../modules/DayBase";

export default class Day19 extends DayBase {
    protected async run(input: FileHandle): Promise<any> {
        const lineIt = this.lineIterator(input);

        // Parse available towels into tree structure
        let line = await lineIt.next();
        let towels = new Towels();
        for (const towel of line.split(', ')) {
            towels.addAvailable(towel);
        }
        this.printAvailable(towels);
        await this.wait(1);

        // I later thought of a much easier-to-implement way to do the
        // input pattern checking for Part 1. No clue if it would be
        // faster or not, and it doesn't help with Part 2 anyway.
        const ptnPossible = new RegExp('^(' + line.replace(/, /g, '|') + ')*$');

        // Part 1: number of input patterns possible to create with towels
        let numPossible = 0;
        // Part 2: number of ways to make input patterns
        let numArrangements = 0;

        lineIt.next(); // empty line
        let i = 0;
        while (line = await lineIt.next()) {
            const solns = this.checkPattern(towels, line);
            if (solns.count > 0)
            {
                //if (arrangement.join('') !== line) {
                //    throw new Error('Towel result doesn\'t match input pattern');
                //}
                numPossible++;
                numArrangements += solns.count;
                this.logLine(`Pattern possible in ${solns.count} ways: ${solns.towels.join(' ')}`);
            } else {
                this.logLine(`Pattern impossible: ${line}`);
            }
            // Compare with regex result out of curiosity
            if ((solns.count > 0) !== ptnPossible.test(line)) {
                this.logLine('- Regex possibility check doesn\'t match!');
            }

            i++;
            if (i % 10 === 0) {
                await this.wait(1);
                if (this.cancelling) { return 'Cancelled'; }
            }
        }
        this.logLine();
        this.logLine(`Number of possible patterns: ${numPossible}`);
        this.logLine(`Number of ways to make patterns: ${numArrangements}`);
    }

    checkPattern(avTowels: Towels, pattern: string): TowelSolutions {
        // Find number of ways to make pattern with towels & return one of them

        // Keep track of the number of solutions for substrings after each stripe,
        // to 
        let partialSolns: TowelSolutions[] = Array(pattern.length).fill(null)
            .map(_ => ({ count: 0 } as TowelSolutions));
        // Add the trivial single solution for an empty substring
        // (which will trigger backtracking when a full solution is found)
        partialSolns.push({ count: 1, towels: [] });

        const stack: Towels[] = [];
        let iStripe = 0;
        while (true) {
            // If the solutions from this point on are already known,
            // skip adding any more towels; else, try adding the
            // shortest matching towel for the remaining stripes
            let solns = partialSolns[iStripe];
            let newTowel: Towels = null;
            if (solns.count === 0) {
                newTowel = avTowels.findAvailable(pattern.substring(iStripe));
            }

            // If no new towel was found, backtrack and try to
            // find a longer towel for the previous stripes
            while (newTowel === null) {
                if (stack.length === 0) {
                    // No more possible matching towels
                    return partialSolns[0];
                }
                const lastTowel = stack.pop();
                iStripe -= lastTowel.stripes;
                newTowel = lastTowel.findAvailable(pattern.substring(iStripe));

                // Add found solutions to those for the next towel back
                const prevSolns = partialSolns[iStripe];
                if (solns.count > 0) {
                    prevSolns.count += solns.count;
                    prevSolns.towels = [lastTowel.pattern, ...solns.towels];
                }
                solns = prevSolns;
            }

            // Add the newly found towel
            stack.push(newTowel);
            iStripe += newTowel.stripes;
        }
    }

    printAvailable(towels: Towels) {
        this.logLine('Available towels (*):');
        for (let [lvl, ptn, available] of towels.print()) {
            this.log(' '.repeat(lvl) + '- ');
            if (available) {
                this.logLine(ptn + ' (*)', '--yellow');
            } else {
                this.logLine(ptn);
            }
        }
        this.logLine();
    }
};

// Store available towels as a tree based on the stripe patterns
class Towels {
    readonly pattern: string;
    readonly stripes: number;
    available: boolean = false;
    private children = new Map<string, Towels>();

    constructor(pattern: string = '') {
        this.pattern = pattern;
        this.stripes = pattern.length;
    }

    addAvailable(pattern: string) {
        // Recursively create and traverse children for each stripe in the pattern
        if (pattern.length === 0) {
            this.available = true;
            return;
        }
        const nextStripe = pattern[0];
        let child = this.children.get(nextStripe);
        if (!child) {
            child = new Towels(this.pattern + nextStripe);
            this.children.set(nextStripe, child);
        }
        child.addAvailable(pattern.substring(1));
    }

    findAvailable(pattern: string): Towels {
        // Find the shortest available descendant towel
        // that matches the start of the pattern
        const child = this.children.get(pattern[this.stripes]);
        if (child === undefined) {
            return null;
        }
        if (child.available) {
            return child;
        }
        return child.findAvailable(pattern);
    }

    *print(level = 0): Generator<[number, string, boolean]> {
        // Recursively print children
        const keys = [...this.children.keys()].sort();
        let nextLevel = level;
        for (const k of keys) {
            const child = this.children.get(k);
            // Skip intermediate only children
            if (keys.length > 1 || child.available) {
                yield [level, child.pattern, child.available];
                nextLevel = level + 1;
            }
            for (const x of child.print(nextLevel)) {
                yield x;
            }
        }
    }
};

type TowelSolutions = {
    count: number,
    towels: string[]
};