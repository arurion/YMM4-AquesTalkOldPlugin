// AqOldHost: 32bit helper that loads an old (pre-2011 license) AquesTalk.dll
// and synthesizes one utterance to a WAV file.
// Usage: AqOldHost.exe <dllPath> <speed 50-300> <outWavPath>
// The phonetic string (Shift_JIS bytes) is read from stdin.
#include <windows.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

typedef unsigned char *(__stdcall *SyntheFn)(const char *koe, int speed, int *size);
typedef void (__stdcall *FreeWaveFn)(unsigned char *wav);

int main(int argc, char **argv) {
    if (argc != 4) {
        fprintf(stderr, "usage: AqOldHost <dllPath> <speed> <outWav>\n");
        return 2;
    }
    const char *dllPath = argv[1];
    int speed = atoi(argv[2]);
    const char *outPath = argv[3];
    if (speed < 50) speed = 50;
    if (speed > 300) speed = 300;

    // Read phonetic string from stdin (raw bytes, Shift_JIS).
    size_t cap = 4096, len = 0;
    char *koe = (char *)malloc(cap);
    if (!koe) return 3;
    for (;;) {
        if (len + 1024 >= cap) {
            cap *= 2;
            char *p = (char *)realloc(koe, cap);
            if (!p) { free(koe); return 3; }
            koe = p;
        }
        size_t n = fread(koe + len, 1, 1024, stdin);
        len += n;
        if (n < 1024) break;
    }
    koe[len] = '\0';
    // Trim trailing CR/LF.
    while (len > 0 && (koe[len - 1] == '\n' || koe[len - 1] == '\r'))
        koe[--len] = '\0';
    if (len == 0) { fprintf(stderr, "empty input\n"); free(koe); return 4; }

    HMODULE dll = LoadLibraryA(dllPath);
    if (!dll) {
        fprintf(stderr, "LoadLibrary failed: %lu\n", GetLastError());
        free(koe);
        return 5;
    }
    SyntheFn synthe = (SyntheFn)GetProcAddress(dll, "AquesTalk_Synthe");
    FreeWaveFn freeWave = (FreeWaveFn)GetProcAddress(dll, "AquesTalk_FreeWave");
    if (!synthe || !freeWave) {
        fprintf(stderr, "GetProcAddress failed\n");
        free(koe);
        return 6;
    }

    int size = 0;
    unsigned char *wav = synthe(koe, speed, &size);
    free(koe);
    if (!wav || size <= 0) {
        fprintf(stderr, "AquesTalk_Synthe failed: size=%d\n", size);
        return 7;
    }

    FILE *fp = fopen(outPath, "wb");
    if (!fp) {
        fprintf(stderr, "cannot open output\n");
        freeWave(wav);
        return 8;
    }
    fwrite(wav, 1, (size_t)size, fp);
    fclose(fp);
    freeWave(wav);
    return 0;
}
