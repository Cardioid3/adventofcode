import java.io.File;
import java.util.ArrayList;
import java.util.Collections;
import java.util.HashMap;
import java.util.HashSet;
import java.util.Iterator;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import java.util.Scanner;

import java.io.FileNotFoundException;

class Valve implements Comparable<Valve> {
	String name;
	int flowRate;
	HashMap<String, Integer> tunnels = new HashMap<String, Integer>();
	public Valve(String name, int flowRate, String[] tunnels) {
		this.name = name;
		this.flowRate = flowRate;
		// Set edge length to 1
		for (String tunnel : tunnels) {
			this.tunnels.put(tunnel, 1);
		}
	}
	public int compareTo(Valve rhs) {
		// Sort by flow rate, descending
		return -(this.flowRate - rhs.flowRate);
	}
}

class Path implements Comparable<Path> {
	String currentValve = "";
	String previousValve = "";
	String moves = "";
	HashSet<String> openValves = new HashSet<String>();
	int timeRemaining = 0;
	int pressure = 0;
	int heuristic = 0;
	public Path(String startValve, int timeRemaining) {
		this.currentValve = startValve;
		this.moves = startValve;
		this.timeRemaining = timeRemaining;
	}
	Path copy() {
		Path newPath = new Path(this.currentValve, this.timeRemaining);
		newPath.openValves = (HashSet)this.openValves.clone();
		newPath.moves = this.moves;
		newPath.pressure = this.pressure;
		newPath.heuristic = this.heuristic;
		return newPath;
	}
	boolean currentValveIsOpen() {
		return this.openValves.contains(this.currentValve);
	}
	public int compareTo(Path rhs) {
		// Sort by increasing pressure, then by increasing rem. time
		int thisCost = this.pressure + this.heuristic;
		int rhsCost = rhs.pressure + rhs.heuristic;
		if (thisCost != rhsCost) {
			return thisCost - rhsCost;
		} else {
			return this.timeRemaining - rhs.timeRemaining;
		}
	}
	void calcHeuristic(ArrayList<Valve> valvesByFlowRate) {
		// As an upper bound for the remaining pressure, assume that the
		// unopened valve with the highest flow rate can be opened next,
		// followed by the next-highest valve two minutes after, etc.
		int time = this.timeRemaining - 1;
		int heur = 0;
		Iterator<Valve> it = valvesByFlowRate.iterator();
		Valve v;
		l: while (time > 0) {
			// Next valve, skipping already opened valves
			do {
				if (!it.hasNext()) {break l;}
				v = it.next();
			} while (this.openValves.contains(v));

			heur += time * v.flowRate;
			time -= 2;
		}
		this.heuristic = heur;
	}
}

public class Day16 {

	public static void main (String[] args)
	throws FileNotFoundException {
		// Open file
		File inputFile = new File("input.txt");
		Scanner fileReader = new Scanner(inputFile);

		Pattern ptn = Pattern.compile(
			"Valve (\\w+) has flow rate=(\\d+); tunnels? leads? to valves? ((?:\\w+, )*\\w+)"
		);
		HashMap<String, Valve> valvesByName = new HashMap<String, Valve>();
		ArrayList<Valve> valvesByFlowRate = new ArrayList<Valve>();

		// Parse valves and their connections
		while (fileReader.hasNextLine()) {
			String line = fileReader.nextLine();
			Matcher m = ptn.matcher(line);
			if (m.matches()) {
				String valveName = m.group(1);
				int flowRate = Integer.parseInt(m.group(2));
				String[] tunnels = m.group(3).split(", ");
				Valve valve = new Valve(valveName, flowRate, tunnels);
				valvesByName.put(valveName, valve);
				if (valve.flowRate > 0) {
					valvesByFlowRate.add(valve);
				}
			} else {
				System.out.println("Unmatched line: " + line);
			}
		}
		Collections.sort(valvesByFlowRate);
		System.out.print("Highest valve flow rates:");
		for (Valve v : valvesByFlowRate) {
			System.out.print(" " + v.flowRate);
		}
		System.out.println();

		// Bypass pass-through valves (only two connections & no flow)
		Iterator<String> valveIt = valvesByName.keySet().iterator();
		while (valveIt.hasNext()) {
			Valve v = valvesByName.get(valveIt.next());
			if (v.flowRate == 0 && v.tunnels.size() == 2) {
				// Connect the two neighbouring valves with each other,
				// summing their distances (but not overwriting a direct link)
				String[] tunnels = v.tunnels.keySet().toArray(new String[2]);
				int dist = v.tunnels.get(tunnels[0]) + v.tunnels.get(tunnels[1]);
				Valve v1 = valvesByName.get(tunnels[0]);
				Valve v2 = valvesByName.get(tunnels[1]);
				if (!v1.tunnels.containsKey(v2.name) ||
				    dist < v1.tunnels.get(v2.name)) {
					v1.tunnels.put(v2.name, dist);
				}
				v1.tunnels.remove(v.name);
				if (!v2.tunnels.containsKey(v1.name) ||
				    dist < v2.tunnels.get(v1.name)) {
					v2.tunnels.put(v1.name, dist);
				}
				v2.tunnels.remove(v.name);
				valveIt.remove();
			}
		}
		for (Valve v : valvesByName.values()) {
			System.out.println(String.format(
				"Tunnels from valve %s (%d): %s",
				v.name, v.flowRate, v.tunnels
			));
		}

		// Part 1: find the most pressure that can be released in 30 minutes

		// Use an inverted version of A* to find the highest-cost path,
		// using a heuristic to estimate the highest possible cost for the
		// remaining time. An equivalent Dijkstra can't guarantee optimality.
		String startValve = "AA";
		int numMinutes = 30;

		ArrayList<Path> openSet = new ArrayList<Path>();
		Path maxPath = new Path(startValve, numMinutes);
		maxPath.calcHeuristic(valvesByFlowRate);
		openSet.add(maxPath);
		int numIters = 0;
		while (true) {
			numIters++;
			maxPath = Collections.max(openSet);
			openSet.remove(maxPath);
			if (numIters % 100 == 0) {
				System.out.println(String.format(
					"Current best: %s (pressure: %d, heuristic: %d, " +
					"rem time: %d, set size: %d)",
					maxPath.currentValve, maxPath.pressure, maxPath.heuristic,
					maxPath.timeRemaining, openSet.size()
				));
			}
			if (maxPath.timeRemaining == 0) {
				// Done
				break;
			}
			Valve currentValve = valvesByName.get(maxPath.currentValve);

			// Possible next steps: open this valve, or move to another
			// If flowrate is 0, don't bother
			boolean currentValveIsOpen = maxPath.currentValveIsOpen();
			if (currentValve.flowRate > 0 && !currentValveIsOpen) {
				Path next = maxPath.copy();
				next.openValves.add(currentValve.name);
				next.timeRemaining--;
				next.moves += "*";
				// Opened valve will release pressure over the remaining minutes
				next.pressure += next.timeRemaining * currentValve.flowRate;
				next.calcHeuristic(valvesByFlowRate);
				openSet.add(next);
			}
			for (String nextValve : currentValve.tunnels.keySet()) {
				// Skip if moving directly back to the previous valve
				// (unless it may just have been opened)
				if (!currentValveIsOpen &&
				    nextValve.equals(maxPath.previousValve)) {
					continue;
				}
				Path next = maxPath.copy();
				next.currentValve = nextValve;
				next.previousValve = maxPath.currentValve;
				next.timeRemaining -= currentValve.tunnels.get(nextValve);
				next.moves += " " + nextValve;
				next.calcHeuristic(valvesByFlowRate);
				openSet.add(next);
			}

			if (openSet.size() == 0) {
				System.out.println("No solution found");
				break;
			}
		}

		System.out.println(String.format(
			"Highest pressure: %d", maxPath.pressure
		));

		// Part 2: find the most pressure that can be released in
		// 26 minutes by two independent players
	}
}
