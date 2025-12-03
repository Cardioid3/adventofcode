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
	long bit = 0;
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

class Player implements Comparable<Player> {
	int index;
	String currentValve = "";
	String previousValve = "";
	//String moves = "";
	int timeRemaining = 0;

	public Player(int index) {
		this.index = index;
	}
	Player copy() {
		Player newPlayer = new Player(this.index);
		newPlayer.currentValve = this.currentValve;
		newPlayer.previousValve = this.previousValve;
		//newPlayer.moves = this.moves;
		newPlayer.timeRemaining = this.timeRemaining;
		return newPlayer;
	}
	public int compareTo(Player rhs) {
		// Sort by remaining time
		return this.timeRemaining - rhs.timeRemaining;
	}
}

class Path implements Comparable<Path> {
	ArrayList<Player> players = new ArrayList<Player>();
	HashSet<String> openValves = new HashSet<String>();
	int pressure = 0;
	int heuristic = 0;

	public Path() {}
	public Path(String[] playerStart, int timeRemaining) {
		int i = 0;
		for (String startValve : playerStart) {
			Player player = new Player(i);
			player.currentValve = startValve;
			//player.moves = startValve;
			player.timeRemaining = timeRemaining;
			this.players.add(player);
			i++;
		}
	}
	Path copy() {
		Path newPath = new Path();
		for (Player player : this.players) {
			newPath.players.add(player.copy());
		}
		newPath.openValves = (HashSet)this.openValves.clone();
		newPath.pressure = this.pressure;
		newPath.heuristic = this.heuristic;
		return newPath;
	}
	int timeRemaining() {
		// Get the maximum timeRemaining among players
		int time = 0;
		for (Player player : this.players) {
			time = Math.max(time, player.timeRemaining);
		}
		return time;
	}
	void calcHeuristic(ArrayList<Valve> valvesByFlowRate) {
		// As an upper bound for the remaining pressure, assume that the
		// unopened valve with the highest flow rate can be opened next,
		// followed by the next-highest valve two minutes after, etc.
		ArrayList<Integer> time = new ArrayList<Integer>(this.players.size());
		for (Player player : this.players) {
			time.add(player.timeRemaining);
		}
		// Use the player with the most time remaining at any point
		Collections.sort(time, Collections.reverseOrder());
		int maxTime = time.get(0);

		int heur = 0;
		Iterator<Valve> it = valvesByFlowRate.iterator();
		Valve v;
		l: while (maxTime > 0) {
			// Next valve, skipping already opened valves
			do {
				if (!it.hasNext()) {break l;}
				v = it.next();
			} while (this.openValves.contains(v));

			heur += maxTime * v.flowRate;
			maxTime -= 2;
			time.set(0, maxTime);
			Collections.sort(time, Collections.reverseOrder());
		}

		this.heuristic = heur;
	}
	public int compareTo(Path rhs) {
		// Sort by estimated total cost
		int thisCost = this.pressure + this.heuristic;
		int rhsCost = rhs.pressure + rhs.heuristic;
		return thisCost - rhsCost;
	}
}

public class Day16 {

	static HashMap<String, Valve> valvesByName = new HashMap<String, Valve>();
	static ArrayList<Valve> valvesByFlowRate = new ArrayList<Valve>();

	static String getHash(Path path) {
		// A string that's unique for each meaningfully different game state
		// Bitmap of open valves
		long open = 0;
		for (String name : path.openValves) {
			open |= valvesByName.get(name).bit;
		}
		// Player positions (disregarding order) & time remaining
		ArrayList<String> playerPos = new ArrayList<String>(path.players.size());
		for (Player p : path.players) {
			playerPos.add(p.currentValve + "(" + p.timeRemaining + ")");
		}
		Collections.sort(playerPos);
		return String.format("%d,%s", open, playerPos);
	}

	static int zstar(Path startPath) {
		// Find the series of moves releasing the most pressure
		HashMap<String, Path> openSet = new HashMap<String, Path>();
		Path maxPath = startPath;
		maxPath.calcHeuristic(valvesByFlowRate);
		openSet.put(getHash(maxPath), maxPath);

		int numIters = 0;
		while (true) {
			numIters++;
			maxPath = Collections.max(openSet.values());
			openSet.remove(getHash(maxPath));

			// Move only the player with the most time remaining,
			// to keep the players in sync as much as possible
			Player player = Collections.max(maxPath.players);

			if (numIters % 200 == 0) {
				System.out.println(String.format(
					"Current best pressure: %d (heuristic: %d, " +
					"rem time: %d, set size: %d)",
					maxPath.pressure, maxPath.heuristic,
					player.timeRemaining, openSet.size()
				));
			}
			if (player.timeRemaining <= 0) {
				// No player can have time left; done
				return maxPath.pressure;
			}
			Valve valve = valvesByName.get(player.currentValve);

			// Possible next steps: open this valve, or move to another
			// If flowrate is 0, don't bother
			boolean currentValveIsOpen = maxPath.openValves.contains(
				player.currentValve);
			if (valve.flowRate > 0 && !currentValveIsOpen) {
				Path next = maxPath.copy();
				Player nextPlayer = next.players.get(player.index);
				next.openValves.add(valve.name);
				nextPlayer.timeRemaining--;
				//nextPlayer.moves += "*";
				// Opened valve will release pressure over the remaining minutes
				next.pressure += nextPlayer.timeRemaining * valve.flowRate;
				next.calcHeuristic(valvesByFlowRate);

				// If an equal state is in the open set,
				// skip if the pressure isn't higher
				String hash = getHash(next);
				if (openSet.containsKey(hash) &&
				    openSet.get(hash).compareTo(next) >= 0) {
					continue;
				}
				openSet.put(hash, next);
			}
			for (String nextValve : valve.tunnels.keySet()) {
				// Skip if moving directly back to the previous valve
				// (unless it may just have been opened)
				if (!currentValveIsOpen &&
				    nextValve.equals(player.previousValve)) {
					continue;
				}
				Path next = maxPath.copy();
				Player nextPlayer = next.players.get(player.index);
				nextPlayer.currentValve = nextValve;
				nextPlayer.previousValve = player.currentValve;
				// Moving can costs more than 1 minute depending on the number of
				// tunnels traversed. This may bring the remaining time under 0,
				// but no pressure is released by moving anyway.
				nextPlayer.timeRemaining -= valve.tunnels.get(nextValve);
				//nextPlayer.moves += " " + nextValve;
				next.calcHeuristic(valvesByFlowRate);

				// If an equal state is in the open set,
				// skip if the pressure isn't higher
				String hash = getHash(next);
				if (openSet.containsKey(hash) &&
				    openSet.get(hash).compareTo(next) >= 0) {
					continue;
				}
				openSet.put(hash, next);
			}

			if (openSet.size() == 0) {
				System.out.println("No solution found");
				return 0;
			}
		}
	}

	public static void main (String[] args)
	throws FileNotFoundException {
		// Open file
		File inputFile = new File("input.txt");
		Scanner fileReader = new Scanner(inputFile);

		Pattern ptn = Pattern.compile(
			"Valve (\\w+) has flow rate=(\\d+); tunnels? leads? to valves? ((?:\\w+, )*\\w+)"
		);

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
		// Assign each remaining valve a power of 2 for bitmasks
		assert valvesByName.size() <= 64;
		long bit = 1;
		for (Valve v : valvesByName.values()) {
			v.bit = bit;
			System.out.println(String.format(
				"Valve %s: rate %d, bit %d, tunnels %s",
				v.name, v.flowRate, bit, v.tunnels
			));
			bit = bit << 1;
		}

		// Part 1: find the most pressure that can be released in 30 minutes

		// Use an inverted version of A* to find the highest-cost path,
		// using a heuristic to estimate the highest possible cost for the
		// remaining time. An equivalent Dijkstra can't guarantee optimality.
		String startValve = "AA";
		int numMinutes = 30;
		Path startPath = new Path(new String[] { startValve }, numMinutes);
		int maxPressure = zstar(startPath);
		System.out.println(String.format(
			"Highest pressure released by human: %d", maxPressure
		));

		// Part 2: find the most pressure that can be released in
		// 26 minutes by two independent players
		numMinutes = 26;
		startPath = new Path(new String[] { startValve, startValve }, numMinutes);
		maxPressure = zstar(startPath);
		System.out.println(String.format(
			"Highest pressure released by human and elephant: %d", maxPressure
		));
	}
}
