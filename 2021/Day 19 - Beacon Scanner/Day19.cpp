#include <algorithm>
#include <array>
#include <assert.h>
#include <fstream>
#include <iostream>
#include <map>
#include <regex>
#include <set>
#include <stdlib.h>
#include <string>
#include <vector>
#include "../helpers.cpp"
using namespace std;

class Vector3 : public array<int, 3> {
	// 3D vector representing a position or offset
	// (not to be confused with the container type "vector")
public:
	Vector3() {
		this->fill(0);
	}
	Vector3(int x, int y, int z) {
		(*this)[0] = x;
		(*this)[1] = y;
		(*this)[2] = z;
	}
	Vector3 operator+(Vector3& rhs) {
		Vector3 out;
		for (int i = 0; i < 3; i++) { out[i] = this->at(i) + rhs[i]; }
		return out;
	}
	Vector3 operator-(Vector3& rhs) {
		Vector3 out;
		for (int i = 0; i < 3; i++) { out[i] = this->at(i) - rhs[i]; }
		return out;
	}
};

class Matrix3 {
	// 3x3 rotation matrix
public:
	array<int, 9> values = { 0 };

	bool operator<(const Matrix3& rhs) const noexcept {
		return this->values < rhs.values;
	}
	bool operator==(const Matrix3& rhs) const noexcept {
		return this->values == rhs.values;
	}
	Matrix3 operator*(Matrix3& rhs) {
		// matrix * matrix
		Matrix3 out;
		for (int i = 0; i < 3; i++) {
			for (int j = 0; j < 3; j++) {
				for (int k = 0; k < 3; k++) {
					out.values[3 * i + j] += this->values[3 * i + k] * rhs.values[3 * k + j];
				}
			}
		}
		return out;
	}
	Vector3 operator*(Vector3& vec) {
		// matrix * vector
		Vector3 out;
		for (int i = 0; i < 3; i++) {
			for (int j = 0; j < 3; j++) {
				out[i] += this->values[3 * i + j] * (vec[j]);
			}
		}
		return out;
	}
	void identity() {
		this->values = { 1, 0, 0, 0, 1, 0, 0, 0, 1 };
	}
	void normalise() {
		// Disregard 180-degree flips by inverting all signs
		// so the first row always has a +1
		for (int i = 0; i < 3; i++) {
			for (int j = 0; j < 3; j++) {
				if (i == 0 && this->values[3 * i + j] > 0) {
					// Already positive; don't do anything
					return;
				}
				// Only one nonzero value per row, so no need to check more
				this->values[3 * i + j] *= -1;
			}
		}
	}
	void flipRow(int i) {
		// Flip signs in row i
		for (int j = 0; j < 3; j++) {
			this->values[3 * i + j] *= -1;
		}
	}
	void permute(int r1, int r2, int r3) {
		// Swap rows according to the given order of the numbers 0, 1, 2
		for (int j = 0; j < 3; j++) {
			array<int, 3> column = { this->values[j], this->values[3 + j], this->values[6 + j] };
			this->values[j] = column[r1];
			this->values[3 + j] = column[r2];
			this->values[6 + j] = column[r3];
		}
	}
	Matrix3 inverse() {
		// The inverse of an orthogonal matrix is equal to its transpose
		Matrix3 out;
		for (int i = 0; i < 3; i++) {
			for (int j = 0; j < 3; j++) {
				out.values[3 * i + j] = this->values[3 * j + i];
			}
		}
		return out;
	}
	Matrix3 flipped() {
		// Flip all signs
		Matrix3 out;
		for (int i = 0; i < 9; i++) {
			out.values[i] = -this->values[i];
		}
		return out;
	}
};

template <typename T>
class Counter : public map<T, int> {
	// Helper class for counting occurences of values and keeping track of the mode (maximum count)
public:
	T modeValue;
	int modeCount = 0;
	void add(T value) {
		int newCount;
		if (this->count(value) == 0) {
			newCount = (*this)[value] = 1;
		}
		else {
			newCount = (*this)[value] += 1;
		}
		if (newCount > this->modeCount) {
			this->modeValue = value;
			this->modeCount = newCount;
		}
	}
};

class BeaconDiff {
	// Difference vector between two beacons, including the actual coordinate differences
	// as well as their sorted absolute values, which are invariant to scanner rotation
public:
	int idx1 = -1;
	int idx2 = -1;
	Vector3 diffs;
	Vector3 absDiff;

	BeaconDiff() {}
	BeaconDiff(int idx1, Vector3 beacon1, int idx2, Vector3 beacon2) {
		this->idx1 = idx1;
		this->idx2 = idx2;
		for (int i = 0; i < 3; i++) {
			this->diffs[i] = beacon1[i] - beacon2[i];
			this->absDiff[i] = abs(beacon1[i] - beacon2[i]);
		}
		sort(this->absDiff.begin(), this->absDiff.end());
	}

	bool operator<(const BeaconDiff& rhs) const noexcept {
		return this->absDiff < rhs.absDiff;
	}
	bool operator==(const BeaconDiff& rhs) const noexcept {
		return this->absDiff == rhs.absDiff;
	}
	Matrix3 getMatrix() {
		// Construct a transformation matrix such that m * diffs = absDiff
		Matrix3 m;
		// Find positions of diffs in absDiff
		vector<int> remaining = { 0,1,2 };
		for (int i = 0; i < 3; i++) {
			for (vector<int>::iterator it = remaining.begin(); it != remaining.end(); ++it) {
				int j = *it;
				if (abs(this->diffs[i]) == this->absDiff[j]) {
					// Insert +/- 1 at row j col i
					m.values[3 * j + i] = this->diffs[i] >= 0 ? 1 : -1;
					remaining.erase(it);
					break;
				}
			}
		}
		assert(m * this->diffs == this->absDiff);
		return m;
	}
};

class Scanner {
public:
	int id = -1;
	Vector3 position;
	Matrix3 orientation;
	vector<Vector3> beacons;

	Scanner(int id) {
		this->id = id;
		this->orientation.identity();
	}
	vector<BeaconDiff> getDiffs() {
		int numBeacons = this->beacons.size();
		int numDiffs = numBeacons * (numBeacons - 1) / 2;
		vector<BeaconDiff> diffs(numDiffs);
		int idx = 0;
		for (int i = 0; i < numBeacons; i++) {
			for (int j = i + 1; j < numBeacons; j++) {
				diffs[idx] = BeaconDiff(i, this->beacons[i],
				                        j, this->beacons[j]);
				idx++;
			}
		}
		sort(diffs.begin(), diffs.end());
		// Check that no pairs have the same difference and no diffs have
		// three repeated distances or two zeros, which makes matching the beacons a lot easier
		int numSameDiffs = 0;
		int numThreeEqualOrTwoZeros = 0;
		for (int i = 0; i < diffs.size(); i++) {
			if (i > 0 && diffs[i].absDiff == diffs[i - 1].absDiff) {
				numSameDiffs++;
			}
			// If a*b == a*c == b*c, then either a == b == c or at least two values are zero
			if (diffs[i].absDiff[0] * diffs[i].absDiff[1] == diffs[i].absDiff[0] * diffs[i].absDiff[2] &&
				diffs[i].absDiff[0] * diffs[i].absDiff[1] == diffs[i].absDiff[1] * diffs[i].absDiff[2]) {
				numThreeEqualOrTwoZeros += 1;
			}
		}
		if (numSameDiffs > 0) {
			cerr << "Scanner " << this->id << " has beacons with equal differences\n";
		}
		if (numThreeEqualOrTwoZeros > 0) {
			cerr << "Scanner " << this->id << " has beacon diffs with three repeated distances or two zeros\n";
		}
		return diffs;
	}
};

bool checkAmbiguousRotations(Vector3& diffs, Matrix3 rotation, Matrix3& targetRotation) {
	// Check if any possible rotation matrix that gives the same result on the given diffs
	// matches the target matrix (assuming not all three diff coordinates are the same)
	int i = 0;
	while (true) {
		// If two diff values are the same, swap rows (and flip them if the signs differ)
		if (abs(diffs[0]) == abs(diffs[1])) {
			rotation.permute(1, 0, 2);
			if (diffs[0] != diffs[1]) { rotation.flipRow(0); rotation.flipRow(1); }
			rotation.normalise();
		}
		else if (abs(diffs[0]) == abs(diffs[2])) {
			rotation.permute(2, 1, 0);
			if (diffs[0] != diffs[2]) { rotation.flipRow(0); rotation.flipRow(2); }
			rotation.normalise();
		}
		else if (abs(diffs[1]) == abs(diffs[2])) {
			rotation.permute(0, 2, 1);
			if (diffs[1] != diffs[2]) { rotation.flipRow(1); rotation.flipRow(2); }
			rotation.normalise();
		}
		if (rotation == targetRotation) { return true; }

		// Check for zeros in the diff  (assuming there's at most one zero, otherwise
		// some combinations would be missed and the swaps would get in the way)
		while (i < 3 && diffs[i] != 0) { i++; }
		if (i >= 3) { break; }
		// Zero found; change the sign in its matrix row and retry swaps
		rotation.flipRow(i); rotation.normalise();
		if (rotation == targetRotation) { return true; }
	}
	return false;
}

int matchScanners(Scanner& refScanner, vector<BeaconDiff>& refDiffs,
                  Scanner& scanner, vector<BeaconDiff>& scanDiffs, int minBeacons) {
	// Use a "wisdom of the crowd" approach to find the matching beacons, scanner orientation and position;
	// return the number of matched beacons (0 if less than minBeacons)
	int minMatches = minBeacons * (minBeacons - 1) / 2;
	vector<BeaconDiff>::iterator refIt = refDiffs.begin();
	vector<BeaconDiff>::iterator scanIt = scanDiffs.begin();
	vector<BeaconDiff> refIntersect;
	vector<BeaconDiff> scanIntersect;
	// Find matching differences (similar to built-in set_difference)
	while (refIt != refDiffs.end() && scanIt != scanDiffs.end()) {
		if (*refIt < *scanIt) { ++refIt; }
		else {
			if (!(*scanIt < *refIt)) {
				// Items are equivalent: add to intersections
				refIntersect.push_back(*refIt);
				scanIntersect.push_back(*scanIt);
				refIt++;
			}
			++scanIt;
		}
	}
	int numIntersections = refIntersect.size();
	if (numIntersections < minMatches) { return 0; }
	cout << "Scanner " << refScanner.id << " matches scanner " << scanner.id << " with "
	     << numIntersections << " matching pairs\n";

	// Find the most common beacons & rotation between the matching diffs
	vector<Matrix3> matrices(numIntersections);
	Counter<Matrix3> rotCounts;
	Counter<int> refBeacons;
	Counter<int> scanBeacons;
	for (int i = 0; i < numIntersections; i++) {
		Matrix3 refMatrix = refIntersect[i].getMatrix();
		Matrix3 scanMatrix = scanIntersect[i].getMatrix();
		Matrix3 rotation = refMatrix.inverse() * scanMatrix;
		assert(rotation * scanIntersect[i].diffs == refIntersect[i].diffs);
		// If the matching pairs have their beacons in the opposite order, the matrix will
		// have its signs flipped; consolidate the two cases by normalising the matrix' signs
		rotation.normalise();

		matrices[i] = rotation;
		rotCounts.add(rotation);
	}
	Matrix3 modeRotation = rotCounts.modeValue;

	// Remove matching pairs with the wrong rotation, and count which beacons
	// appear in matching pairs to match individual beacons
	refIt = refIntersect.begin();
	scanIt = scanIntersect.begin();
	vector<Matrix3>::iterator rotIt = matrices.begin();
	map<int, Counter<int>> beaconMatchCounts;
	while (refIt != refIntersect.end()) {
		BeaconDiff refDiff = *refIt; BeaconDiff scanDiff = *scanIt;
		Matrix3 rot = *rotIt;
		bool rotMatch = rot == modeRotation;
		if (!rotMatch) {
			// Check different possible rotations for diffs with duplicate or zero distances
			rotMatch = checkAmbiguousRotations(refDiff.diffs, rot, modeRotation);
			if (!rotMatch) {
				// Remove match
				refIt = refIntersect.erase(refIt);
				scanIt = scanIntersect.erase(scanIt);
				rotIt = matrices.erase(rotIt);
				continue;
			}
		}
		assert(rot * scanDiff.diffs == refDiff.diffs ||
		       rot.flipped() * scanDiff.diffs == refDiff.diffs);
		// If pair (a,b) matches pair (c,d), increment counters a[c], a[d], b[c] and b[d]
		// The right beacon combinations will add up across all matches;
		// the wrong ones will only occur once
		if (beaconMatchCounts.count(scanDiff.idx1) == 0) {
			beaconMatchCounts[scanDiff.idx1] = Counter<int>();
		}
		if (beaconMatchCounts.count(scanDiff.idx2) == 0) {
			beaconMatchCounts[scanDiff.idx2] = Counter<int>();
		}
		beaconMatchCounts[scanDiff.idx1].add(refDiff.idx1);
		beaconMatchCounts[scanDiff.idx1].add(refDiff.idx2);
		beaconMatchCounts[scanDiff.idx2].add(refDiff.idx1);
		beaconMatchCounts[scanDiff.idx2].add(refDiff.idx2);
		refIt++; scanIt++; rotIt++;
	}
	cout << "- Most common rotation occurs " << matrices.size() << " times\n";

	map<int, int> beaconMatches;
	int numMatches = 0;
	for (map<int, Counter<int>>::iterator scanBeaconIt = beaconMatchCounts.begin();
	     scanBeaconIt != beaconMatchCounts.end(); ++scanBeaconIt) {
		pair<int, Counter<int>> scanBeacon = *scanBeaconIt;
		int scanIdx = scanBeacon.first; Counter<int> matchCounter = scanBeacon.second;
		if (matchCounter.modeCount >= minBeacons - 1) {
			// For minBeacons beacons to match, each beacon must be paired with minBeacons-1 other beacons
			int refIdx = matchCounter.modeValue;
			assert(beaconMatches.count(scanIdx) == 0);
			beaconMatches[scanIdx] = refIdx;
			numMatches++;
		}
	}
	if (numMatches < minBeacons) {
		cout << "- Not enough matching rotations\n";
		return 0;
	}

	// Find the scanner's offset by taking the difference of matching beacons,
	// accounting for the fact that the rotation matrix might still have the wrong sign
	Counter<Vector3> offsetCounts;
	Counter<Vector3> offsetCountsFlipped;
	Matrix3 modeRotationFlipped = modeRotation.flipped();
	for (map<int, int>::iterator beaconIt = beaconMatches.begin(); beaconIt != beaconMatches.end(); ++beaconIt) {
		pair<int, int> beaconPair = *beaconIt;
		int scanIdx = beaconPair.first; int refIdx = beaconPair.second;
		Vector3 refPos = refScanner.beacons[refIdx];
		Vector3 scanPos = modeRotation * scanner.beacons[scanIdx];
		// offset = scanner - refScanner
		//        = (scanner - beacon) - (refScanner - beacon)
		//        = -(beacon - scanner) + (beacon - refScanner)
		//        = -scanPos + refPos
		offsetCounts.add(refPos - scanPos);
		scanPos = modeRotationFlipped * scanner.beacons[scanIdx];
		offsetCountsFlipped.add(refPos - scanPos);
	}
	Vector3 modeOffset = offsetCounts.modeValue;
	int modeOffsetCount = offsetCounts.modeCount;
	if (offsetCountsFlipped.modeCount > offsetCounts.modeCount) {
		// Flipped offsets line up better
		modeOffset = offsetCountsFlipped.modeValue;
		modeOffsetCount = offsetCountsFlipped.modeCount;
		modeRotation = modeRotationFlipped;
	}
	numMatches = modeOffsetCount;
	if (numMatches < minBeacons) {
		cout << "- Not enough matching offsets\n";
		return 0;
	}

	Vector3 modeOffsetRot = refScanner.orientation * modeOffset;
	scanner.position = refScanner.position + modeOffsetRot;
	scanner.orientation = refScanner.orientation * modeRotation;

	pair<int, int> m = *beaconMatches.begin(); int sbi = m.first; int rbi = m.second;
	assert(scanner.orientation * scanner.beacons[sbi] + scanner.position ==
	       refScanner.orientation * refScanner.beacons[rbi] + refScanner.position);

	cout << "- " << numMatches << " beacons matched\n";

	return numMatches;
}


void day19() {
	cout << "== Day 19 ==\n";

	// Load file
	ifstream file;
	file.open(getFolder(__FILE__) + "/input.txt");

	// Part 1: total number of beacons
	vector<Scanner> knownScanners;
	vector<Scanner> unknownScanners;
	Scanner* currentScanner{ NULL };

	string line;
	regex scannerPattern("--- scanner (\\d+) ---");
	regex beaconPattern("(\\-?\\d+),(\\-?\\d+),(\\-?\\d+)");
	smatch matches;
	while (getline(file, line)) {
		if (regex_match(line, matches, scannerPattern)) {
			int id = stoi(matches[1]);
			if (id == 0) {
				// Use first scanner as reference
				knownScanners.push_back(Scanner::Scanner(id));
				currentScanner = &(knownScanners.back());
			}
			else {
				unknownScanners.push_back(Scanner::Scanner(id));
				currentScanner = &(unknownScanners.back());
			}
		}
		else if (currentScanner != NULL && regex_match(line, matches, beaconPattern)) {
			Vector3 coords(stoi(matches[1]), stoi(matches[2]), stoi(matches[3]));
			(*currentScanner).beacons.push_back(coords);
		}
		else if (line != "") {
			cerr << "Unmatched line: " << line << "\n";
		 }
	}

	// Scanners match if at least twelve beacons match
	int minBeacons = 12;
	for (int i = 0; i < knownScanners.size(); i++) {
		Scanner refScanner = knownScanners[i];
		vector<BeaconDiff> refDiffs = refScanner.getDiffs();

		// Match this refScanner against all remaining unknown scanners
		for (vector<Scanner>::iterator unIt = unknownScanners.begin(); unIt != unknownScanners.end(); ) {
			Scanner scanner = *unIt;
			vector<BeaconDiff> scanDiffs = scanner.getDiffs();

			int numMatches = matchScanners(refScanner, refDiffs,
			                               scanner, scanDiffs, minBeacons);

			if (numMatches > 0) {
				// Move scanner to known scanners
				knownScanners.push_back(scanner);
				unIt = unknownScanners.erase(unIt);
			}
			else {
				unIt++;
			}
		}
	}
	cout << "Remaining unmatched scanners: " << unknownScanners.size() << "\n";

	// Find the absolute positions of all beacons and count them
	Counter<Vector3> beaconPositions;
	for (Scanner& scanner : knownScanners) {
		for (Vector3& beacon : scanner.beacons) {
			Vector3 absPos = scanner.orientation * beacon + scanner.position;
			beaconPositions.add(absPos);
		}
	}

	cout << "Total beacons: " << beaconPositions.size() << "\n";

	// Part 2: find largest Manhattan distance between two scanners
	int maxDist = 0;
	for (vector<Scanner>::iterator it1 = knownScanners.begin();
	     it1 != knownScanners.end(); ++it1) {
		Scanner scanner1 = *it1;
		for (vector<Scanner>::iterator it2 = it1 + 1;
			it2 != knownScanners.end(); ++it2) {
			Scanner scanner2 =*it2;
			int dist = abs(scanner2.position[0] - scanner1.position[0])
			         + abs(scanner2.position[1] - scanner1.position[1])
			         + abs(scanner2.position[2] - scanner1.position[2]);
			if (dist > maxDist) { maxDist = dist; }
		}
	}
	cout << "Largest distance between scanners: " << maxDist << "\n";
}