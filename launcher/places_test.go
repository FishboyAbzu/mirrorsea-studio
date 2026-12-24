package main

import (
	"os"
	"path/filepath"
	"reflect"
	"testing"
)

func TestOrder(t *testing.T) {
	d, pl, se, lo := filepath.Join("/x", "data"), filepath.Join("/x", "plug"), filepath.Join("/y", "Games"), filepath.Join("/x", "local")
	l := places(Settings{StudioPath: ` "/my/studio" `}, d, pl, se, lo)
	want := []Place{{"settings", "/my/studio/MirrorseaStudio.exe", false}, {"data", "/x/data/app/MirrorseaStudio.exe", true}, {"plugin", "/x/plug/app/MirrorseaStudio.exe", true}, {"setup", "/y/Games/MirrorseaStudio.exe", false}, {"installed", "/x/local/Programs/Mirrorsea Studio/MirrorseaStudio.exe", false}}
	if !reflect.DeepEqual(l, want) {
		t.Fatalf("%v", l)
	}
	for i := range want {
		if p, ok := pick(l, func(s string) bool { return s == want[i].Exe }); !ok || p != want[i] {
			t.Fatalf("pick %d: %v %v", i, p, ok)
		}
	}
	if p, ok := pick(l, func(string) bool { return false }); ok || p.Name != "settings" {
		t.Fatalf("none there: %v %v", p, ok)
	}
	if l = places(Settings{}, d, pl, se, lo); len(l) != 4 || l[0].Name != "data" {
		t.Fatalf("without settings: %v", l)
	}
	if l = places(Settings{}, d, pl, "", lo); len(l) != 3 || l[2].Name != "installed" {
		t.Fatalf("never installed: %v", l)
	}
	if l = places(Settings{StudioPath: "/X/Data/app/"}, d, pl, se, lo); !l[0].Ours {
		t.Fatalf("a settings folder inside aLogs belongs to it: %v", l[0])
	}
	if l = places(Settings{StudioPath: "/x/data/application"}, d, pl, se, lo); l[0].Ours {
		t.Fatalf("not inside: %v", l[0])
	}
	if l = places(Settings{StudioPath: "/other/Mirror.EXE"}, d, pl, se, lo); l[0].Exe != "/other/Mirror.EXE" {
		t.Fatalf("path of an exe: %v", l[0])
	}
}

func TestArgs(t *testing.T) {
	ours, own := Place{"data", "e", true}, Place{"installed", "e", false}
	for _, c := range []struct {
		p    Place
		with bool
		pid  uint32
		want []string
	}{
		{ours, false, 77, []string{"--launcher", "--data", "/d/studio", "-logFile", "/d/studio/player.log"}},
		{ours, true, 77, []string{"--launcher", "--data", "/d/studio", "-logFile", "/d/studio/player.log", "--parent", "77"}},
		{own, false, 77, []string{"--launcher"}},
		{own, true, 77, []string{"--launcher", "--parent", "77"}},
		{own, true, 0, []string{"--launcher"}},
	} {
		if a := studioArgs(c.p, Settings{CloseWithAlogs: c.with}, "/d", c.pid); !reflect.DeepEqual(a, c.want) {
			t.Fatalf("%v: %v", c, a)
		}
	}
}

func TestVersion(t *testing.T) {
	d := t.TempDir()
	os.WriteFile(filepath.Join(d, "version.json"), []byte(`{"version": "1.0.1270", "build": 1270, "exe": "x"}`), 0644)
	if v := readVersion(filepath.Join(d, "a.exe")); v.Version != "1.0.1270" || v.Build != 1270 {
		t.Fatal(v)
	}
	if v := readVersion(filepath.Join(d, "none", "a.exe")); v.Version != "" {
		t.Fatal(v)
	}
}
