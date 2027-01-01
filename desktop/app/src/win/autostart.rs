// SPDX-License-Identifier: GPL-3.0-or-later
// Additional permission: LICENSES/APP-STORE-EXCEPTION.md
//! Starting NectarLink when the user signs in, so phones can reach this PC
//! without opening it first: a task of the user's own that starts it in the
//! tray (`sign_in_task`), or where Windows doesn't take that, a value under
//! the user's `Run` key. Never both.

#![allow(unsafe_code)]

use std::{
    path::Path,
    sync::atomic::{AtomicBool, Ordering},
};

use windows::{
    Win32::{
        Foundation::{ERROR_FILE_NOT_FOUND, ERROR_SUCCESS},
        System::Registry::{
            HKEY, HKEY_CURRENT_USER, KEY_SET_VALUE, REG_SZ, RRF_RT_REG_BINARY, RegCloseKey, RegDeleteValueW,
            RegGetValueW, RegOpenKeyExW, RegSetValueExW,
        },
    },
    core::HSTRING,
};

use super::sign_in_task;

const RUN_KEY: &str = r"Software\Microsoft\Windows\CurrentVersion\Run";
/// Where Windows notes the startup apps turned off in Task Manager or in its
/// Settings. The `Run` value stays; Windows just doesn't run it.
const APPROVED_KEY: &str = r"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
const VALUE: &str = "Nectarlink";
const ARGUMENTS: &str = "--minimized";

/// Whether the task was found turned off in Task Scheduler.
static TASK_OFF: AtomicBool = AtomicBool::new(false);

/// The command the `Run` value holds.
pub fn command(exe: &Path) -> String {
    format!("\"{}\" {ARGUMENTS}", exe.display())
}

/// Starts this copy of the app at sign-in, or stops doing so. A task that is
/// there already and opens this copy stays as it is, with what the user
/// changed in it, and one they turned off stays off; only one as an earlier
/// version made it is made anew. Asks Task Scheduler:
/// keep it off the GUI thread.
pub fn set(enabled: bool, exe: &Path) -> windows::core::Result<()> {
    if !enabled {
        let task = sign_in_task::remove();
        set_run_value(None)?;
        return task;
    }
    // Windows keeps its note of that for the value alone: a task would start
    // the app all the same.
    if run_value_turned_off() {
        sign_in_task::remove()?;
        return set_run_value(Some(exe));
    }
    if let Ok(Some(task)) = sign_in_task::find()
        && (!task.enabled || (task.opens(exe) && !task.outdated))
    {
        TASK_OFF.store(!task.enabled, Ordering::Relaxed);
        return set_run_value(None);
    }
    match sign_in_task::register(exe, ARGUMENTS) {
        Ok(()) => set_run_value(None),
        Err(e) => {
            tracing::warn!(error = %e, "no task for starting at sign-in; using the Run key");
            set_run_value(Some(exe))
        }
    }
}

/// Writes the `Run` value for `exe`, or deletes it.
fn set_run_value(exe: Option<&Path>) -> windows::core::Result<()> {
    let mut key = HKEY::default();
    // SAFETY: opens a key under HKCU with a valid path; closed below.
    unsafe { RegOpenKeyExW(HKEY_CURRENT_USER, &HSTRING::from(RUN_KEY), None, KEY_SET_VALUE, &mut key) }
        .ok()?;
    let result = if let Some(exe) = exe {
        let wide: Vec<u16> = command(exe).encode_utf16().chain(std::iter::once(0)).collect();
        // SAFETY: the data is a null-terminated UTF-16 string of the given size.
        unsafe {
            RegSetValueExW(
                key,
                &HSTRING::from(VALUE),
                None,
                REG_SZ,
                Some(std::slice::from_raw_parts(wide.as_ptr().cast::<u8>(), wide.len() * 2)),
            )
        }
        .ok()
    } else {
        // SAFETY: deletes one value of the open key.
        let deleted = unsafe { RegDeleteValueW(key, &HSTRING::from(VALUE)) };
        if deleted == ERROR_FILE_NOT_FOUND { Ok(()) } else { deleted.ok() }
    };
    // SAFETY: the key was opened above.
    unsafe {
        let _ = RegCloseKey(key);
    }
    result
}

/// Whether the user turned NectarLink off in Windows: its task, as [`set`]
/// found it, or its `Run` value.
pub fn turned_off_in_windows() -> bool {
    TASK_OFF.load(Ordering::Relaxed) || run_value_turned_off()
}

/// Whether the user turned NectarLink off in Task Manager or in Windows'
/// Settings, so Windows skips its `Run` value.
fn run_value_turned_off() -> bool {
    let mut note = [0u8; 12];
    let mut size = note.len() as u32;
    // SAFETY: `note` and `size` describe a live buffer of that many bytes.
    let status = unsafe {
        RegGetValueW(
            HKEY_CURRENT_USER,
            &HSTRING::from(APPROVED_KEY),
            &HSTRING::from(VALUE),
            RRF_RT_REG_BINARY,
            None,
            Some(note.as_mut_ptr().cast()),
            Some(&mut size),
        )
    };
    status == ERROR_SUCCESS && says_off(&note[..note.len().min(size as usize)])
}

/// Windows' note: 2 or 6 in the first byte is on, 3 or 7 off (then when).
fn says_off(note: &[u8]) -> bool {
    note.first().is_some_and(|flags| flags & 1 == 1)
}

/// Forgets that it was turned off there, before [`set`]. Only when the user
/// turns it on in the app: it's their choice, not the app's.
pub fn allow_in_windows() -> windows::core::Result<()> {
    if TASK_OFF.load(Ordering::Relaxed) {
        sign_in_task::remove()?;
        TASK_OFF.store(false, Ordering::Relaxed);
    }
    let mut key = HKEY::default();
    // SAFETY: opens a key under HKCU with a valid path; closed below.
    let opened = unsafe {
        RegOpenKeyExW(HKEY_CURRENT_USER, &HSTRING::from(APPROVED_KEY), None, KEY_SET_VALUE, &mut key)
    };
    if opened == ERROR_FILE_NOT_FOUND {
        return Ok(());
    }
    opened.ok()?;
    // SAFETY: deletes one value of the open key, which is then closed.
    let deleted = unsafe {
        let deleted = RegDeleteValueW(key, &HSTRING::from(VALUE));
        let _ = RegCloseKey(key);
        deleted
    };
    if deleted == ERROR_FILE_NOT_FOUND { Ok(()) } else { deleted.ok() }
}

/// Whether an executable is an installed copy (under Program Files, or in
/// the folder setup installed it to), as opposed to a build being run from
/// its folder.
pub fn is_installed(exe: &Path) -> bool {
    let installed_to = super::reg_string(
        windows::Win32::System::Registry::HKEY_LOCAL_MACHINE,
        r"Software\Nectarlink",
        "InstallDir",
    );
    is_installed_in(exe, installed_to.as_deref())
}

fn is_installed_in(exe: &Path, installed_to: Option<&str>) -> bool {
    let exe = exe.to_string_lossy().to_lowercase();
    let under = |dir: &str| exe.starts_with(&format!("{}\\", dir.to_lowercase().trim_end_matches('\\')));
    ["ProgramFiles", "ProgramW6432", "ProgramFiles(x86)"]
        .iter()
        .filter_map(|var| std::env::var(var).ok())
        .any(|dir| under(&dir))
        || installed_to.is_some_and(|dir| !dir.trim().is_empty() && under(dir))
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn starts_minimized_from_the_exe() {
        assert_eq!(
            command(Path::new(r"C:\Program Files\Nectarlink\nectarlink-desktop.exe")),
            r#""C:\Program Files\Nectarlink\nectarlink-desktop.exe" --minimized"#
        );
    }

    #[test]
    fn reads_windows_note_about_a_startup_app() {
        assert!(!says_off(&[2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0]));
        assert!(!says_off(&[6, 0, 0, 0]));
        assert!(says_off(&[3, 0, 0, 0, 0x10, 0x20, 0x30, 0x40, 0x50, 0x60, 0xDC, 1]));
        assert!(says_off(&[7]));
        assert!(!says_off(&[]));
    }

    #[test]
    fn builds_are_not_installed_copies() {
        assert!(!is_installed(Path::new(
            r"C:\Users\me\src\nectarlink\target\release\nectarlink-desktop.exe"
        )));
        if let Ok(dir) = std::env::var("ProgramFiles") {
            assert!(is_installed(&Path::new(&dir).join("Nectarlink").join("nectarlink-desktop.exe")));
        }
    }

    #[test]
    fn a_copy_in_the_folder_setup_chose_is_installed() {
        let exe = Path::new(r"D:\Apps\Nectarlink\nectarlink-desktop.exe");
        assert!(is_installed_in(exe, Some(r"d:\apps\nectarlink")));
        assert!(is_installed_in(exe, Some(r"D:\Apps\Nectarlink\")));
        assert!(!is_installed_in(exe, Some(r"D:\Apps\Nectar")));
        assert!(!is_installed_in(exe, Some("")));
        assert!(!is_installed_in(exe, None));
    }
}
