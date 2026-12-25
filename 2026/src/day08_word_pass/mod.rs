use std::fs;
use std::path::PathBuf;

use regex::Regex;

pub fn run(path: PathBuf) {
    let contents = fs::read_to_string(path.join("input.txt"))
        .expect("Error reading input file");

    let (_, [seed]) = Regex::new(r"Seed: (\w+)").unwrap()
        .captures(&contents).expect("Seed not found").extract();
    let (_, [start]) = Regex::new(r"Password start: (\d+)").unwrap()
        .captures(&contents).expect("Start not found").extract();
    let (_, [length]) = Regex::new(r"Password length: (\d+)").unwrap()
        .captures(&contents).expect("Length not found").extract();

    let mut start = start.parse::<usize>().unwrap() - 1; // 0-based
    let length = length.parse::<usize>().unwrap();
    println!("seed: {seed}, start: {start}, length: {length}");

    // Example input
    // let seed = "abcde";
    // let mut start = 59 as usize;
    // let length = 8 as usize;

    // Part 1: find password at substring of procedurally repeated string
    let password1 = get_password(seed, start, length);
    println!("Password 1: {password1}");

    // Part 2: find password at much further substring
    start += 100_000_000_000_000;
    let password2 = get_password(seed, start, length);
    println!("Password 2: {password2}");
}

fn get_password(seed: &str, start: usize, length: usize) -> String {
    // Instead of building up the seed to the required length, work backwards
    // to calculate the original seed chars corresponding to each password char
    let seed: Vec<char> = seed.chars().collect();
    let seed_len = seed.len();

    let mut password = String::new();
    for pos in start..(start+length) {
        let mut i = pos;
        while i >= seed_len {
            i = reduce(i, seed_len);
        }
        password.push(seed[i]);
    }
		return password;
}

fn reduce(pos: usize, seed_len: usize) -> usize {
    // Find the position of the password char that the char at pos was copied from
    // Truncate the resulting i to find the size of the block the char is in
    let block_i = rev_tri(pos, seed_len) as usize;
    // Start position of the copied block containing pos
    let block_start_pos = tri(block_i, seed_len);
    // Original block runs from i-1 to 2i-2; subtract the char's offset
    // from the original block's end position to reverse the block
    return 2 * block_i - 2 - (pos - block_start_pos);
}

fn tri(i: usize, seed_len: usize) -> usize {
    // Get the 0-based position that the copied length-i block of letters ends up at
    // (triangle numbers offset by the starting seed length)
    return i * (i - 1) / 2 + seed_len;
}

fn rev_tri(pos: usize, seed_len: usize) -> f64 {
    // Solve pos = tri(i, seed_len) for i using the quadratic formula
    if pos < seed_len {
        panic!("invalid position");
    }
    // i^2 / 2 - i / 2 + (seed_len - pos) = 0
    // d = b^2 - 4ac
    let d = 0.25 + 2.0 * ((pos - seed_len) as f64);
    // i = (-b + sqrt(d)) / (2a)  (positive solution only)
    return d.sqrt() + 0.5;
}