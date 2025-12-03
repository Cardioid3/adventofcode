#include <iostream>
using namespace std;

static string getFolder(string path) {
	return path.substr(0, path.find_last_of("/\\"));
}