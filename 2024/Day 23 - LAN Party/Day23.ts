import { FileHandle } from "node:fs/promises";
import DayBase from "../modules/DayBase";
import VisBuffer from "../modules/VisBuffer";

export default class Day23 extends DayBase {
    protected async run(input: FileHandle): Promise<any> {
        this.send('reset');

        // Part 1: sets of 3 mutually connected computers
        // that include one starting with 't'
        Computer.clear();
        let numTTriples = 0;

        // Part 2: largest clique (complete subgraph)
        Clique.clear();

        let iters = 0;
        const visEdgeBuffer = new VisBuffer<[string, string]>(
            this.send.bind(this, 'edges'));
        for await (const line of this.readLines(input)) {
            if (++iters % 50 === 0) {
                await this.wait(1);
                if (this.cancelling) { return 'Cancelled'; }
            }

            const names = line.split('-', 2);
            if (names.length !== 2) {
                throw new Error(`error parsing line: ${line}`);
            }
            visEdgeBuffer.push([names[0], names[1]]);

            // Get or create computers in this pair
            const comps = names.map(name =>
                Computer.get(name) ?? Computer.create(name)
            );

            // Find computers connected to both
            const mutuals = comps[0].intersect(comps[1]);
            if (mutuals.length > 0) {
                // Count K3 cliques involving a 't' computer
                if (comps[0].name[0] === 't' || comps[1].name[0] === 't') {
                    numTTriples += mutuals.length;
                } else {
                    numTTriples += mutuals.filter(c => c[0] === 't').length;
                }
                // Check whether any mutuals are connected to each other to detect larger cliques
                for (const group of findCliques(mutuals.map(c => Computer.get(c)))) {
                    group.push(...comps);
                    const clique = Clique.create(group);
                    clique.deleteDupes();
                }
            }

            // Add connection
            comps[0].connect(comps[1]);
            comps[1].connect(comps[0]);
        }
        visEdgeBuffer.send();
        this.send('nodes', [...Computer.computers.keys()]);

        this.logLine(`Number of T computer triples: ${numTTriples}`);
        this.logLine();

        // Do another pass to try to grow cliques
        let anyChanged: boolean;
        do {
            anyChanged = false;
            const cliques = Clique.cliquesBySize();
            for (const cl of cliques) {
                if (!Clique.cliques.has(cl.id)) {
                    // Deleted during iteration
                    continue;
                }
                anyChanged ||= cl.tryGrow();
            }

            await this.wait(1);
            if (this.cancelling) { return 'Cancelled'; }
        } while (anyChanged);

        const cliqueSizes = Clique.cliquesBySize();
        this.logLine(`${cliqueSizes.length} cliques, the largest are:`);
        for (let i = 0; i < 5; i++) {
            const password = [...cliqueSizes[i].memberNames].sort().join(',');
            this.logLine(`- ${password} (${cliqueSizes[i].size})`);
        }

        this.send('nodes', [...cliqueSizes[0].memberNames], '#cd101d');
    }
};

class Computer {
    readonly name: string;
    readonly connections = new Set<string>();
    readonly cliques = new Map<number, Clique>();

    static computers = new Map<string, Computer>();

    private constructor(name: string) {
        this.name = name;
    }

    connect(comp: Computer) {
        this.connections.add(comp.name);
    }

    intersect(comp: Computer): string[] {
        return [...this.connections]
            .filter(c => comp.connections.has(c));
    }

    static get(name: string): Computer {
        return this.computers.get(name);
    }

    static create(name: string): Computer {
        const c = new Computer(name);
        this.computers.set(name, c);
        return c;
    }

    static clear() {
        this.computers.clear();
    }
}

class Clique {
    readonly id: number;
    readonly members: Computer[];
    readonly memberNames: Set<string>;

    private static nextId = 0;
    static cliques = new Map<number, Clique>();

    private constructor(comps: Computer[] = null) {
        this.id = Clique.nextId++;
        this.members = comps ?? [];
        this.memberNames = new Set<string>(this.members.map(c => c.name));
        this.members.forEach(c => c.cliques.set(this.id, this));
    }

    get size() { return this.members.length; }

    add(comp: Computer) {
        this.members.push(comp);
        this.memberNames.add(comp.name);
    }

    tryGrow(): boolean {
        // Find new members by intersecting connections of all members
        let names = [...this.members[0].connections];
        for (let i = 1; i < this.members.length; i++) {
            names = names.filter(c => this.members[i].connections.has(c));
            if (names.length === 0)
                return false;
        }
        // Find mutual connections of new members;
        // add one group to this clique & make new ones for the others
        const groups = findCliques(names.map(c => Computer.get(c)));
        for (let i = 1; i < groups.length; i++) {
            groups[i].push(...this.members);
            const cl = Clique.create(groups[i]);
            cl.deleteDupes();
        }
        groups[0].forEach(c => this.add(c));
        this.deleteDupes();
        return true;
    }

    delete() {
        this.members.forEach(c => c.cliques.delete(this.id));
        Clique.cliques.delete(this.id);
    }

    deleteDupes() {
        // Find and delete cliques with the same or a subset of the members
        for (const c of this.members) {
            for (const [id, cl] of c.cliques) {
                if (id !== this.id && all(cl.members, c => this.memberNames.has(c.name))) {
                    cl.delete();
                }
            }
        }
    }

    static create(comps: Computer[]): Clique {
        const cl = new Clique(comps);
        this.cliques.set(cl.id, cl);
        return cl;
    }

    static cliquesBySize(): Clique[] {
        return [...this.cliques.values()]
            .sort((a, b) => -a.size + b.size);
    }

    static clear() {
        this.cliques.clear();
    }
}

function findCliques(comps: Computer[]): Computer[][] {
    // Find groups of mutually connected computers
    const cliques = [[comps[0]]];
    for (let i = 1; i < comps.length; i++) {
        // Add each computer to all groups it is fully connected to
        const comp = comps[i];
        let num = 0;
        for (const clique of cliques) {
            if (all(clique, c => c.connections.has(comp.name))) {
                clique.push(comp);
                num++;
            }
        }
        // If it can't be added to any, create new clique
        if (num === 0) {
            cliques.push([comp]);
        }
    }
    return cliques;
}

function all<T>(arr: Iterable<T>, func: (t: T) => boolean) {
    for (const t of arr) {
        if (!func(t))
            return false;
    }
    return true;
}