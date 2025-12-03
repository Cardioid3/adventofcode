#include <fstream>
#include <iostream>
#include <string>
#include <vector>
#include "../helpers.cpp"
using namespace std;

class SnailNumber {
public:
	vector<int> numbers;
	vector<int> depths;
	SnailNumber() {}

	void parse(string input) {
		this->numbers.clear();
		this->depths.clear();
		int depth = 0;
		bool lastCharIsDigit = false;
		for (char c : input) {
			switch (c) {
			case '[':
				depth++;
				lastCharIsDigit = false;
				break;
			case ']':
				depth--;
				lastCharIsDigit = false;
				break;
			case ',':
				lastCharIsDigit = false;
				break;
			default:
				if (lastCharIsDigit) {
					// add digit to last number
					this->numbers.back() *= 10;
					this->numbers.back() += (c & 0xf);
				}
				else {
					// add number
					this->numbers.push_back(c & 0xf);
					this->depths.push_back(depth);
				}
				lastCharIsDigit = true;
				break;
			}
		}
	}

	void printNumbers() {
		for (int i = 0; i < this->numbers.size(); i++) {
			cout << "[" << this->depths[i] << "]" << this->numbers[i] << " ";
		}
		cout << "\n";
	}

	void operator+=(SnailNumber rhs) {
		// Addition: join both sides in a new pair
		// (i.e., concatenate numbers and increment depths)
		this->numbers.insert(this->numbers.end(), rhs.numbers.begin(), rhs.numbers.end());
		this->depths.insert(this->depths.end(), rhs.depths.begin(), rhs.depths.end());
		for (int& depth : this->depths) {
			depth++;
		}
		this->reduce();
	}

	SnailNumber operator+(SnailNumber rhs) {
		SnailNumber res;
		res.numbers = this->numbers;
		res.depths = this->depths;
		res += rhs;
		return res;
	}

	bool explode() {
		// Remove pairs of depth 4, adding the values to neighbouring numbers
		for (int i = 0; i < this->numbers.size(); i++) {
			if (this->depths[i] > 4) {
				// Find deepest pair (although depths > 5 shouldn't occur)
				while (this->depths[i + 1] > this->depths[i]) {
					i++;
				}
				// Add the values of pair (i,i+1) to the numbers on either side
				if (i > 0) {
					this->numbers[i - 1] += this->numbers[i];
				}
				if (i + 1 < this->numbers.size() - 1) {
					this->numbers[i + 2] += this->numbers[i + 1];
				}
				// Replace the pair with a 0
				this->numbers[i] = 0;
				this->depths[i]--;
				this->numbers.erase(this->numbers.begin() + i + 1);
				this->depths.erase(this->depths.begin() + i + 1);
				//cout << "explode: "; this->printNumbers();
				return true;
			}
		}
		return false;
	}

	bool split() {
		// Make a new pair from values >= 10
		for (int i = 0; i < this->numbers.size(); i++) {
			if (this->numbers[i] >= 10) {
				// Insert first number of new pair (half the value rounded down)
				int half = this->numbers[i] / 2;
				int depth = this->depths[i] + 1;
				this->numbers.insert(this->numbers.begin() + i, half);
				this->depths.insert(this->depths.begin() + i, depth);
				// Change old number to second number of pair (half the value rounded up)
				this->numbers[i + 1] -= half;
				this->depths[i + 1]++;
				//cout << "split: "; this->printNumbers();
				return true;
			}
		}
		return false;
	}

	void reduce() {
		// Alternate N explosions with 1 split until stable
		bool changed = true;
		//cout << "before reduction: "; this->printNumbers();
		while (changed) {
			changed = this->explode();
			if (changed) { continue; }
			changed = this->split();
		}
	}

	int magnitude() {
		// Recursively calculate 3*(left magnitude) + 2*(right magnitude) using stacks
		vector<bool> sides; // 0 = next number on left; 1 = next number on right
		vector<int> magnitudes;
		for (int i = 0; i < this->numbers.size(); i++) {
			this->addMag(magnitudes, sides, this->numbers[i], this->depths[i]);
		}
		return magnitudes.front();
	}
private:
	void addMag(vector<int>& magnitudes, vector<bool>& sides, int number, int depth) {
		while (magnitudes.size() <= depth) {
			magnitudes.push_back(0);
			sides.push_back(0);
		}
		if (sides.back()) {
			// Add right number, and bubble resulting magnitude up
			int mag = 3 * magnitudes.back() + 2 * number;
			magnitudes.pop_back();
			sides.pop_back();
			this->addMag(magnitudes, sides, mag, depth - 1);
		} else {
			// Add left number
			magnitudes.back() = number;
			sides.back() = true;
		}
	}
};

void day18() {
	cout << "== Day 18 ==\n";

	// Load file
	ifstream file;
	file.open(getFolder(__FILE__) + "/input.txt");

	// Part 1: magnitude of total sum of lines
	vector<SnailNumber> numbers;
	SnailNumber sum;

	string line;
	getline(file, line);
	sum.parse(line);
	numbers.push_back(sum);
	//sum.printNumbers();

	while (getline(file, line)) {
		SnailNumber addend;
		addend.parse(line);
		numbers.push_back(addend);
		sum += addend;
		//sum.printNumbers();
	}
	cout << "Total magnitude: " << sum.magnitude() << "\n";

	// Part 2: largest magnitude of a sum of two lines
	int maxMag = 0;
	for (int i = 0; i < numbers.size(); i++) {
		for (int j = 0; j < numbers.size(); j++) {
			if (i != j) {
				int mag = (numbers[i] + numbers[j]).magnitude();
				if (mag > maxMag) {
					maxMag = mag;
				}
			}
		}
	}
	cout << "Maximum magnitude: " << maxMag << "\n";
}