package main

import (
	"encoding/json"
	"os"
	"path/filepath"
	"strconv"
	"strings"
)

// Place is a folder that may hold the app. Ours: one of the two folders that belong to aLogs. An app there is told to keep everything it writes in this plug-in's data folder;
// an app the player installed by himself keeps its own places.
type Place struct {
	Name string // "settings", "data", "plugin", "setup", "installed"
	Exe  string
	Ours bool
}

func sameOrInside(p, dir string) bool {
	if dir == "" {
		return false
	}
	p, dir = strings.ToLower(filepath.Clean(p)), strings.ToLower(filepath.Clean(dir))
	return p == dir || strings.HasPrefix(p, dir+string(filepath.Separator))
}

// places lists where the app may be, in the order they are tried: the folder from the settings, <data>\app, <plug-in folder>\app, the folder the installer was told, its usual folder.
func places(s Settings, data, plugin, setup, local string) []Place {
	dataApp, pluginApp := "", ""
	if data != "" {
		dataApp = filepath.Join(data, "app")
	}
	if plugin != "" {
		pluginApp = filepath.Join(plugin, "app")
	}
	var l []Place
	if p := strings.Trim(strings.TrimSpace(s.StudioPath), "\""); p != "" {
		if !strings.EqualFold(filepath.Ext(p), ".exe") {
			p = filepath.Join(p, studioExe)
		}
		l = append(l, Place{"settings", p, sameOrInside(p, dataApp) || sameOrInside(p, pluginApp)})
	}
	if dataApp != "" {
		l = append(l, Place{"data", filepath.Join(dataApp, studioExe), true})
	}
	if pluginApp != "" {
		l = append(l, Place{"plugin", filepath.Join(pluginApp, studioExe), true})
	}
	if setup != "" {
		l = append(l, Place{"setup", filepath.Join(setup, studioExe), false})
	}
	if local != "" {
		l = append(l, Place{"installed", filepath.Join(local, "Programs", "Mirrorsea Studio", studioExe), false})
	}
	return l
}

// pick returns the first place that holds the app; when none does, the first one of the list and false.
func pick(l []Place, exists func(string) bool) (Place, bool) {
	for _, p := range l {
		if exists(p.Exe) {
			return p, true
		}
	}
	if len(l) == 0 {
		return Place{}, false
	}
	return l[0], false
}

func isFile(p string) bool {
	fi, err := os.Stat(p)
	return err == nil && !fi.IsDir()
}

// studioArgs are the app's switches (its PluginHost.cs and AppPaths.cs): --data = where it writes, --parent = close when that process is gone, --launcher = aLogs does not start it itself.
// -logFile is Unity's own switch: without it Player.log goes to AppData\LocalLow.
func studioArgs(p Place, s Settings, data string, alogs uint32) []string {
	a := []string{"--launcher"}
	if p.Ours {
		a = append(a, "--data", studioData(data), "-logFile", filepath.Join(studioData(data), "player.log"))
	}
	if s.CloseWithAlogs && alogs != 0 {
		a = append(a, "--parent", strconv.FormatUint(uint64(alogs), 10))
	}
	return a
}

func studioData(data string) string { return filepath.Join(data, "studio") }

// Version is version.json beside the app's exe (made by make_release.py): with it the page and the updater can compare what is installed with the newest release.
type Version struct {
	Version string `json:"version"`
	Build   int    `json:"build"`
}

func readVersion(exe string) Version {
	v := Version{}
	if b, err := os.ReadFile(filepath.Join(filepath.Dir(exe), "version.json")); err == nil {
		json.Unmarshal(b, &v)
	}
	return v
}
