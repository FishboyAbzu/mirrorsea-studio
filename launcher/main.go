// Mirrorsea Studio launcher for aLogs.
// aLogs starts this as: mirrorsea-launcher.exe --parent <pid> --data <folder>
// It opens Mirrorsea Studio on request from the plug-in page and reports status.
package main

import (
	"encoding/json"
	"fmt"
	"os"
	"os/exec"
	"path/filepath"
	"sort"
	"strconv"
	"strings"
	"syscall"
	"time"
	"unsafe"
)

var version = "dev" // set by the build: -ldflags "-X main.version=1.0.0"
const studioExe = "MirrorseaStudio.exe"

type Settings struct {
	StudioPath     string `json:"studio_path"`
	OpenOnStart    bool   `json:"open_on_start"`
	CloseOnLeave   bool   `json:"close_on_leave"`
	CloseWithAlogs bool   `json:"close_with_alogs"`
}

var (
	dataDir, hostedDir string
	pluginDir          string // where this launcher lies
	parentHandle       syscall.Handle
	parentPID          uint32
	logFile            *os.File
	ourPID             uint32
	ourPlace           Place // where the app we started lies
	lastAction         string
	lastError          string
	inJob              bool
)

func logf(f string, a ...interface{}) {
	if logFile != nil {
		fmt.Fprintf(logFile, "%s %s\n", time.Now().Format("2006-01-02 15:04:05"), fmt.Sprintf(f, a...))
	}
}

func loadSettings() Settings {
	s := Settings{}
	if b, err := os.ReadFile(filepath.Join(dataDir, "settings.json")); err == nil {
		json.Unmarshal(b, &s)
	}
	return s
}

// studio is the app this launcher opens (see places.go for the order) and whether it is there.
func studio(s Settings) (Place, bool) {
	return pick(places(s, dataDir, pluginDir, setupFolder(), os.Getenv("LOCALAPPDATA")), isFile)
}

// setupFolder is where the player let the installer put the app: its entry in Windows' list of installed programs. "" when there is none.
func setupFolder() string {
	name, _ := syscall.UTF16PtrFromString(`Software\Microsoft\Windows\CurrentVersion\Uninstall\MirrorseaStudio`)
	value, _ := syscall.UTF16PtrFromString("InstallLocation")
	var k syscall.Handle
	if syscall.RegOpenKeyEx(syscall.HKEY_CURRENT_USER, name, 0, syscall.KEY_READ, &k) != nil {
		return ""
	}
	defer syscall.RegCloseKey(k)
	buf := make([]uint16, 1024)
	typ, size := uint32(0), uint32(len(buf)*2)
	if syscall.RegQueryValueEx(k, value, nil, &typ, (*byte)(unsafe.Pointer(&buf[0])), &size) != nil || typ != syscall.REG_SZ {
		return ""
	}
	return syscall.UTF16ToString(buf[:size/2])
}

// ---- processes ----

// findStudio returns a running app: the one that lies at exe if there is one, else any other copy of it.
func findStudio(exe string) (uint32, bool) {
	h, err := syscall.CreateToolhelp32Snapshot(syscall.TH32CS_SNAPPROCESS, 0)
	if err != nil {
		return 0, false
	}
	defer syscall.CloseHandle(h)
	var pe syscall.ProcessEntry32
	pe.Size = uint32(unsafe.Sizeof(pe))
	other := uint32(0)
	for err = syscall.Process32First(h, &pe); err == nil; err = syscall.Process32Next(h, &pe) {
		if strings.EqualFold(syscall.UTF16ToString(pe.ExeFile[:]), studioExe) {
			if strings.EqualFold(imagePath(pe.ProcessID), filepath.Clean(exe)) {
				return pe.ProcessID, true
			}
			other = pe.ProcessID
		}
	}
	return other, other != 0
}

func imagePath(pid uint32) string {
	h, err := syscall.OpenProcess(0x1000, false, pid) // QUERY_LIMITED_INFORMATION
	if err != nil {
		return ""
	}
	defer syscall.CloseHandle(h)
	buf := make([]uint16, 1024)
	n := uint32(len(buf))
	if r, _, _ := procQueryFullProcessImageName.Call(uintptr(h), 0, uintptr(unsafe.Pointer(&buf[0])), uintptr(unsafe.Pointer(&n))); r == 0 {
		return ""
	}
	return syscall.UTF16ToString(buf[:n])
}

// watchParent opens aLogs' process once: the handle stays its own even if Windows gives the number to another program later. False: it is gone already.
func watchParent() bool {
	if parentPID == 0 {
		return true
	}
	h, err := syscall.OpenProcess(0x00100000, false, parentPID)
	if err == nil {
		parentHandle = h
		return true
	}
	logf("cannot watch aLogs (pid %d): %v", parentPID, err)
	return err != syscall.Errno(87) // ERROR_INVALID_PARAMETER: no such process
}

func parentGone() bool {
	if parentHandle == 0 {
		return false
	}
	r, _ := syscall.WaitForSingleObject(parentHandle, 0)
	return r == 0
}

var (
	user32                        = syscall.NewLazyDLL("user32.dll")
	kernel32                      = syscall.NewLazyDLL("kernel32.dll")
	procEnumWindows               = user32.NewProc("EnumWindows")
	procGetWindowThreadProcessId  = user32.NewProc("GetWindowThreadProcessId")
	procIsWindowVisible           = user32.NewProc("IsWindowVisible")
	procShowWindow                = user32.NewProc("ShowWindow")
	procSetForegroundWindow       = user32.NewProc("SetForegroundWindow")
	procIsIconic                  = user32.NewProc("IsIconic")
	procIsProcessInJob            = kernel32.NewProc("IsProcessInJob")
	procPostMessage               = user32.NewProc("PostMessageW")
	procQueryFullProcessImageName = kernel32.NewProc("QueryFullProcessImageNameW")
)

func focusStudio(pid uint32) bool {
	found := false
	cb := syscall.NewCallback(func(hwnd uintptr, _ uintptr) uintptr {
		var wp uint32
		procGetWindowThreadProcessId.Call(hwnd, uintptr(unsafe.Pointer(&wp)))
		if wp == pid {
			if v, _, _ := procIsWindowVisible.Call(hwnd); v != 0 {
				if ic, _, _ := procIsIconic.Call(hwnd); ic != 0 {
					procShowWindow.Call(hwnd, 9) // SW_RESTORE
				}
				procSetForegroundWindow.Call(hwnd)
				found = true
				return 0
			}
		}
		return 1
	})
	procEnumWindows.Call(cb, 0)
	return found
}

func openStudio() {
	s := loadSettings()
	p, found := studio(s)
	if pid, ok := findStudio(p.Exe); ok {
		focusStudio(pid)
		lastAction = "brought Mirrorsea Studio to the front"
		lastError = ""
		logf("already running (pid %d): focused", pid)
		return
	}
	if !found {
		lastError = "Mirrorsea Studio isn't at " + p.Exe + ": set its folder in this plug-in's settings"
		logf("open: %s", lastError)
		return
	}
	if p.Ours {
		os.MkdirAll(studioData(dataDir), 0755) // Unity opens its log there before the app itself runs
	}
	start := func(flags uint32) (*exec.Cmd, error) {
		cmd := exec.Command(p.Exe, studioArgs(p, s, dataDir, parentPID)...)
		cmd.Dir = filepath.Dir(p.Exe)
		cmd.SysProcAttr = &syscall.SysProcAttr{CreationFlags: flags}
		return cmd, cmd.Start()
	}
	// Leave aLogs' job if it has one, so the Studio stays open when this launcher stops.
	cmd, err := start(0x01000000 | 0x00000200) // BREAKAWAY_FROM_JOB | NEW_PROCESS_GROUP
	if err != nil {
		if cmd, err = start(0x00000200); err == nil {
			inJob = true
		}
	}
	if err != nil {
		lastError = "could not start Mirrorsea Studio: " + err.Error()
		logf("open: %s", lastError)
		return
	}
	ourPID, ourPlace = uint32(cmd.Process.Pid), p
	go cmd.Wait()
	lastAction = "opened Mirrorsea Studio at " + time.Now().Format("15:04")
	lastError = ""
	logf("started %s %v (pid %d, inJob=%v)", p.Exe, cmd.Args[1:], ourPID, inJob)
}

// askToClose lets the app save and close by itself (nothing is killed): one that lies with aLogs picks up a command file in its data folder, any other one gets what a click on the X of its
// window sends.
func askToClose(pid uint32, p Place) {
	if p.Ours {
		dir := filepath.Join(studioData(dataDir), "hosted")
		os.MkdirAll(dir, 0755)
		f := filepath.Join(dir, fmt.Sprintf("cmd-%d.json", time.Now().UnixMilli()))
		if os.WriteFile(f+".tmp", []byte(`{"command": "quit", "from": "launcher"}`), 0644) == nil && os.Rename(f+".tmp", f) == nil {
			logf("asked the Studio to close (pid %d)", pid)
			return
		}
	}
	cb := syscall.NewCallback(func(hwnd uintptr, _ uintptr) uintptr {
		var wp uint32
		procGetWindowThreadProcessId.Call(hwnd, uintptr(unsafe.Pointer(&wp)))
		if v, _, _ := procIsWindowVisible.Call(hwnd); wp == pid && v != 0 {
			procPostMessage.Call(hwnd, 0x0010, 0, 0) // WM_CLOSE
		}
		return 1
	})
	procEnumWindows.Call(cb, 0)
	logf("asked the Studio's window to close (pid %d)", pid)
}

// closeOurs closes the app only when this launcher opened it (also after it has started itself again: then it has another number, but lies at the same place).
func closeOurs() {
	if ourPID == 0 {
		return
	}
	if pid, ok := findStudio(ourPlace.Exe); ok && (pid == ourPID || strings.EqualFold(imagePath(pid), filepath.Clean(ourPlace.Exe))) {
		askToClose(pid, ourPlace)
	}
}

// closeStudio closes the running app that lies where this launcher would open it, for the updater: its files can only be replaced while it is closed.
func closeStudio() {
	p, _ := studio(loadSettings())
	pid, ok := findStudio(p.Exe)
	if !ok || !strings.EqualFold(imagePath(pid), filepath.Clean(p.Exe)) {
		lastAction = "Mirrorsea Studio was not open"
		return
	}
	askToClose(pid, p)
	lastAction, lastError = "asked Mirrorsea Studio to close", ""
}

// ---- hosted protocol ----

func writeStatus() {
	s := loadSettings()
	p, found := studio(s)
	pid, running := findStudio(p.Exe)
	v := readVersion(p.Exe)
	st := map[string]interface{}{
		"time":     time.Now().UnixMilli(),
		"launcher": version,
		"studio": map[string]interface{}{
			"path":    p.Exe,
			"place":   p.Name,
			"version": v.Version,
			"build":   v.Build,
			"found":   found,
			"running": running,
			"pid":     pid,
			"ours":    running && pid == ourPID,
		},
		"last":   lastAction,
		"error":  lastError,
		"in_job": inJob,
	}
	b, _ := json.Marshal(st)
	tmp := filepath.Join(hostedDir, "status.json.tmp")
	if os.WriteFile(tmp, b, 0644) == nil {
		os.Rename(tmp, filepath.Join(hostedDir, "status.json"))
	}
}

// returns true when told to quit
func readCommands() bool {
	m, _ := filepath.Glob(filepath.Join(hostedDir, "cmd-*.json"))
	sort.Strings(m)
	quit := false
	for _, f := range m {
		b, err := os.ReadFile(f)
		os.Remove(f)
		if err != nil {
			continue
		}
		var c map[string]interface{}
		if json.Unmarshal(b, &c) != nil {
			continue
		}
		cmd, _ := c["command"].(string)
		logf("command: %s", cmd)
		switch cmd {
		case "open":
			openStudio()
		case "close":
			closeStudio()
		case "quit":
			quit = true
		}
	}
	return quit
}

func main() {
	args := os.Args[1:]
	for i := 0; i < len(args); i++ {
		switch args[i] {
		case "--parent":
			if i+1 < len(args) {
				v, _ := strconv.ParseUint(args[i+1], 10, 32)
				parentPID = uint32(v)
				i++
			}
		case "--data":
			if i+1 < len(args) {
				dataDir = args[i+1]
				i++
			}
		}
	}
	if dataDir == "" {
		dataDir = os.Getenv("ALOGS_PLUGIN_DATA")
	}
	if dataDir == "" {
		dataDir = filepath.Join(os.Getenv("LOCALAPPDATA"), "aLogs", "plugin-data", "mirrorsea")
	}
	if exe, err := os.Executable(); err == nil {
		pluginDir = filepath.Dir(exe)
	}
	hostedDir = filepath.Join(dataDir, "hosted")
	os.MkdirAll(hostedDir, 0755)
	logFile, _ = os.OpenFile(filepath.Join(dataDir, "launcher.log"), os.O_CREATE|os.O_APPEND|os.O_WRONLY, 0644)
	var r uintptr
	procIsProcessInJob.Call(uintptr(0xFFFFFFFFFFFFFFFF), 0, uintptr(unsafe.Pointer(&r)))
	logf("launcher %s started (parent %d, data %s, launcher in a job: %v)", version, parentPID, dataDir, r != 0)

	if !watchParent() {
		logf("aLogs is gone already")
		return
	}
	if loadSettings().OpenOnStart {
		openStudio()
	}
	for {
		writeStatus()
		if readCommands() {
			break
		}
		if parentGone() {
			logf("aLogs is gone")
			break
		}
		time.Sleep(500 * time.Millisecond)
	}
	if loadSettings().CloseOnLeave {
		closeOurs()
	}
	os.Remove(filepath.Join(hostedDir, "status.json"))
	logf("launcher stopped")
}
