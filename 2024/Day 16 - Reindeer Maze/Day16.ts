import { FileHandle } from "node:fs/promises";
import DayBase from "../modules/DayBase";
import { popMin } from "../modules/GlobalHelpers";

export default class Day16 extends DayBase {
    grid: string[];
    height: number;
    width: number;
    startNode: Node;
    endNode: Node;
    nodes = new Map<number, Node>();
    edges: Edge[] = [];

    readonly turnCost = 1000;
    readonly stepCost = 1;
    readonly startDir = Direction.East;

    protected async run(input: FileHandle): Promise<any> {
        // Parse maze & turn into graph
        this.grid = (await this.readFile(input)).split('\n');
        this.height = this.grid.length;
        this.width = this.grid[0].length;

        const err = this.parseGraph();
        if (err)
            return err;

        // Part 1: find the path with lowest cost
        const bestPaths = this.findBestPaths();
        if (this.cancelling)
            return 'Cancelled';
        if (bestPaths.length === 0)
            return 'No path found';

        this.logLine();
        this.logLine(`${bestPaths.length} best paths found with minimum cost: ${bestPaths[0].cost}`);

        // Part 2: find number of distinct tiles on any tied lowest-cost path
        // Find node tiles on any path
        const numNodeTiles = new Set<number>(
            bestPaths.flatMap(p => [...p.nodesVisited])
        ).size;
        // Find edges on any path & count their inner tiles
        // Combine corresponding directed edges by reducing odd ids by one
        // (since edges are always added two at a time)
        const edgeIds = [...new Set<number>(
            bestPaths.flatMap(p => p.edgesVisited)
                .map(eid => eid - (eid % 2))
        )];
        const numEdgeTiles = edgeIds.map(eid => this.edges[eid].steps - 1)
            .reduce((a, b) => a + b, 0);

        this.logLine(`Total tiles on any best path: ${numNodeTiles + numEdgeTiles}`);
    }

    index(y: number, x: number): number {
        return y * this.width + x;
    }
    coord(i: number): [number, number] {
        return [Math.floor(i / this.width), i % this.width];
    }

    parseGraph(): string {
        // Find start and end
        const start = this.findChar(this.grid, 'S');
        const end = this.findChar(this.grid, 'E');
        if (this.cancelling)
            return 'Cancelled';
        if (start === null)
            return 'No start point found';
        if (end === null)
            return 'No end point found';

        this.startNode = new Node(this.index(...start));
        this.endNode = new Node(this.index(...end));
        this.nodes.set(this.startNode.index, this.startNode);
        this.nodes.set(this.endNode.index, this.endNode);

        // Make graph
        for (const path of this.neighbouringPaths(...start)) {
            const err = this.findEdges(this.startNode, path);
            if (err)
                return err;
        }
    }

    findChar(grid: string[], c: string): [number, number] {
        let y = 0;
        for (const row of grid) {
            const x = row.indexOf(c);
            if (x >= 0) {
                return [y, x];
            }
            y++;
            if (this.cancelling)
                return null;
        }
        return null;
    }

    *neighbouringPaths(y: number, x: number, fromDir: Direction = null): Generator<PathSegment> {
        // Skip the direction 180 from fromDir
        fromDir = turn(fromDir, 2);
        for (let i = 0; i < 4; i++) {
            if (i === fromDir) { continue; }
            const [dy, dx] = neighbours.get(i);
            const ny = y + dy, nx = x + dx;
            if (0 <= ny && ny < this.height
                && 0 <= nx && nx < this.width
                && this.grid[ny].charAt(nx) != '#') {
                yield { dir: i, y: ny, x: nx };
            }
        }
    }

    findEdges(fromNode: Node, path: PathSegment) {
        // Follow path until the next crossroads, dead end, or the end node
        const startDir = path.dir;
        let paths = [path];
        let numSteps = 0;
        let numTurns = 0;
        while (paths.length == 1) {
            const nextPath = paths[0];
            numSteps++;

            if (this.index(nextPath.y, nextPath.x) == this.endNode.index) {
                path = nextPath;
                break;
            }

            if (nextPath.dir !== path.dir) {
                // only 90-degree turns are possible at this point
                numTurns++;
            }

            paths = [...this.neighbouringPaths(nextPath.y, nextPath.x, nextPath.dir)];
            path = nextPath;

            if (this.cancelling)
                return 'Cancelled';
        }

        // Find or create node
        const nodeIndex = this.index(path.y, path.x);
        let node = this.nodes.get(nodeIndex);
        if (node === undefined) {
            node = new Node(nodeIndex);
            this.nodes.set(nodeIndex, node);
        }

        // Create edge (use directed edges to make traversing
        // easier, even though the cost is the same)
        const edge = new Edge(this.edges.length, fromNode, node, path.dir, numSteps, numTurns);
        this.edges.push(edge);
        fromNode.edges.set(startDir, edge);
        const edgeBack = new Edge(this.edges.length, node, fromNode, turn(startDir, 2), numSteps, numTurns);
        this.edges.push(edge);
        node.edges.set(turn(path.dir, 2), edgeBack);

        // Recursively call on the new node's outgoing paths
        for (const nextPath of paths) {
            if (!node.edges.has(nextPath.dir)) {
                this.findEdges(node, nextPath);
            }

            if (this.cancelling)
                return 'Cancelled';
        }
    }

    findBestPaths(): Path[] {
        // Dijkstra
        const start = new Path(this.startNode, this.startDir);
        const openSet = [start];
        // Keep track of the lowest cost to each edge
        const minEdgeCost = new Map<number, number>();

        const bestPaths: Path[] = [];
        let bestCost = Number.MAX_VALUE;
        let iters = 0;
        while (openSet.length > 0) {
            // Find the path with the lowest cost
            const path = popMin(openSet, p => p.cost);

            if (path.cost > bestCost) {
                // No paths better than those already found; done
                break;
            }

            if (path.node.index === this.endNode.index) {
                // (Tied) best path found
                bestPaths.push(path);
                bestCost = path.cost;
            }

            if (++iters % 200 == 0) {
                this.logLine(`Iteration ${iters} (lowest cost: ${path.cost}, open set size: ${openSet.length})`);
            }

            // Follow each new edge & add to set
            for (const dir of path.node.edges.keys()) {
                const edge = path.node.edges.get(dir);

                // Skip if doing a 180 or revisiting a node
                if (dir === turn(path.dir, 2)
                    || (path.nodesVisited.has(edge.toNode.index))) {
                    continue;
                }

                // Get the cost for turning towards the new edge &
                // skip if a previously found path got here with a lower cost
                const turnCost = dir === path.dir ? 0 : this.turnCost;
                if (path.cost + turnCost > (minEdgeCost.get(edge.index) ?? Number.MAX_VALUE)) {
                    continue;
                }

                const edgeCost = this.turnCost * edge.turns + this.stepCost * edge.steps;
                const newPath = path.move(dir, turnCost + edgeCost);
                openSet.push(newPath);
                minEdgeCost.set(edge.index, path.cost + turnCost);

                if (this.cancelling) { return null; }
            }

            if (this.cancelling) { return null; }
        }

        return bestPaths;
    }
}

type PathSegment = {
    y: number,
    x: number,
    dir: Direction
};

enum Direction {
    East = 0,
    South = 1,
    West = 2,
    North = 3
}

const neighbours = new Map<Direction, [number, number]>([
    [Direction.East, [0, 1]],
    [Direction.South, [1, 0]],
    [Direction.West, [0, -1]],
    [Direction.North, [-1, 0]]
]);

function turn(dir: Direction, turns: number): Direction {
    return ((dir + turns) % 4 + 4) % 4;
}

class Node {
    index: number;
    edges = new Map<Direction, Edge>();

    constructor(index: number) {
        this.index = index;
    }
}

class Edge {
    index: number;
    fromNode: Node;
    toNode: Node;
    finalDir: Direction;
    steps = 0;
    turns = 0;
    constructor(index: number, fromNode: Node, toNode: Node, finalDir: Direction, steps: number = 0, turns: number = 0) {
        this.index = index;
        this.fromNode = fromNode;
        this.toNode = toNode;
        this.finalDir = finalDir;
        this.steps = steps;
        this.turns = turns;
    }
}

class Path {
    node: Node;
    dir: Direction;
    cost = 0;
    nodesVisited = new Set<number>();
    edgesVisited: number[] = [];

    constructor(node: Node, dir: Direction) {
        this.node = node;
        this.dir = dir;
        this.nodesVisited.add(node.index);
    }

    move(dir: Direction, cost: number): Path {
        const edge = this.node.edges.get(dir);
        const newPath = new Path(edge.toNode, edge.finalDir);
        newPath.cost = this.cost + cost;

        for (const i of this.nodesVisited) {
            newPath.nodesVisited.add(i);
        }
        newPath.edgesVisited = this.edgesVisited.slice();
        newPath.edgesVisited.push(edge.index);

        return newPath;
    }
}
