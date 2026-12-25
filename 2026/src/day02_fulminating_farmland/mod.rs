use std::collections::HashMap;
use std::fs;
use std::path::PathBuf;

pub fn run(path: PathBuf) {
	let contents = fs::read_to_string(path.join("input.txt"))
        .expect("Error reading input file");

	let colours = HashMap::from([
		('r', 0),
		('o', 1),
		('y', 2),
		('g', 3),
		('b', 4),
		('v', 5)
	]);

	// Part 1: total distance after moving to a sequence of colour positions
	let mut pos = 0;
	let mut dist = 0;

	let mut colour_counts = HashMap::new();
	for c in contents.chars() {
		if c == '\n' { continue; }

		let next_pos = colours.get(&c).expect("Unknown colour");
		// Go to the next spot of this colour (same as current = dist 6)
		dist += (next_pos - pos + 5) % 6 + 1;
		pos = *next_pos;

		// Keep track of colour counts in the program for Part 2
		let count = colour_counts.entry(c).or_insert(0);
        *count += 1;
	}

	println!("Total distance for program: {dist}");

	// Part 2: total distance for greedily rearranged program
	// (at each step, go to the furthest colour not yet used)
	pos = 0;
	dist = 0;

	// The solution will always just group the colours in the order rvbgyo
	let rev_colour_order = ['r', 'v', 'b', 'g', 'y', 'o'];
	for c in rev_colour_order {
		let next_pos = colours.get(&c).expect("Unknown colour");
		let count = match colour_counts.get(&c) {
			None => 0,
			Some(v) => *v
		};
		if count != 0 {
			// Add the distance to the next colour as before,
			// plus 6 steps for each colour repeat
			dist += (next_pos - pos + 5) % 6 + 1
				+ 6 * (count - 1);
			pos = *next_pos;
		}
	}

	println!("Total distance for rearranged program: {dist}");
}