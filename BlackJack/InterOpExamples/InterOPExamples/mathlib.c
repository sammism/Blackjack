int add(int a, int b) { return a + b; }
void for_each(const int* a, int n, void (*cb)(int)) { for (int i = 0; i < n; i++) cb(a[i]); }