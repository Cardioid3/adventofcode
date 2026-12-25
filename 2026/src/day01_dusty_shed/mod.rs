use std::collections::HashMap;
use std::fs;
use std::path::PathBuf;

pub fn run(path: PathBuf) {
	let contents = fs::read_to_string(path.join("input.txt"))
        .expect("Error reading input file");

	// Part 1: product of three most common thing ids
	// Part 1: product of three least common thing ids
	let mut id_counts = HashMap::new();
	for id in contents.lines() {
		let count = id_counts.entry(id).or_insert(0);
        *count += 1;
	}
	let mut values: Vec<_> = id_counts.values().copied().collect();
	values.sort();
	let min_top3_count = values[values.len() - 3];
	let max_bottom3_count = values[2];

	let mut top3_id_product = 1;
	let mut top3_num_ids = 0;
	let mut bottom3_id_product = 1;
	let mut bottom3_num_ids = 0;
	for (id, count) in id_counts.iter() {
		if count >= &min_top3_count {
			top3_id_product *= id.parse::<i32>().expect("Error parsing id");
			top3_num_ids += 1;
		}
		if count <= &max_bottom3_count {
			bottom3_id_product *= id.parse::<i32>().expect("Error parsing id");
			bottom3_num_ids += 1;
		}
	}
	if top3_num_ids != 3 {
		panic!("multiple ids tied for third most common");
	}
	if bottom3_num_ids != 3 {
		panic!("multiple ids tied for third least common");
	}
	
	println!("Product of three most common ids: {top3_id_product}");
	println!("Product of three least common ids: {bottom3_id_product}");
}