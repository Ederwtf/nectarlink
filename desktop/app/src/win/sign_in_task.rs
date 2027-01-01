// SPDX-License-Identifier: GPL-3.0-or-later
// Additional permission: LICENSES/APP-STORE-EXCEPTION.md
//! The task that opens NectarLink when the user signs in. Windows opens what
//! the `Run` key names one after the other and may wait half a minute for
//! each, so there the app can come minutes late; a task starts on its own.
//! Each account has one, which needs no administrator: its trigger names
//! that account alone.

#![allow(unsafe_code)]

use std::path::Path;

use windows::{
    Win32::{
        Foundation::{E_FAIL, ERROR_FILE_NOT_FOUND},
        System::{
            Com::{CLSCTX_INPROC_SERVER, CoCreateInstance},
            TaskScheduler::{
                ITaskFolder, ITaskService, TASK_CREATE_OR_UPDATE, TASK_LOGON_INTERACTIVE_TOKEN, TaskScheduler,
            },
            Variant::VARIANT,
        },
    },
    core::{BSTR, Error, Result},
};

use super::{audio::ComGuard, unlock::current_user_sid};

/// Everything loads from the disk at once right after signing in. The app
/// starts in the tray, so what the user looks at goes first.
const DELAY: &str = "PT20S";
/// What it was before: at the same second as Bisel, both took twice as long.
const FORMER_DELAY: &str = "PT3S";

/// This account's task, as Windows has it.
pub struct Found {
    /// Off when somebody turned it off in Task Scheduler.
    pub enabled: bool,
    /// As an earlier version of the app made it.
    pub outdated: bool,
    program: String,
}

impl Found {
    fn new(enabled: bool, definition: &str) -> Self {
        let outdated = definition.contains(&format!("<Delay>{FORMER_DELAY}</Delay>"));
        Self { enabled, outdated, program: program_in(definition) }
    }

    /// Whether it opens this very copy.
    pub fn opens(&self, exe: &Path) -> bool {
        self.program.eq_ignore_ascii_case(&exe.to_string_lossy())
    }
}

/// The program a task's definition opens, without its quotes.
fn program_in(definition: &str) -> String {
    let command = definition.split_once("<Command>").and_then(|(_, rest)| rest.split_once("</Command>"));
    let text = command.map_or("", |(command, _)| command.trim());
    let text = text.replace("&quot;", "\"").replace("&apos;", "'").replace("&lt;", "<").replace("&gt;", ">");
    text.replace("&amp;", "&").trim_matches('"').to_owned()
}

/// This account's task, if there is one.
pub fn find() -> Result<Option<Found>> {
    let _com = ComGuard::new();
    let name = name(&sid()?);
    let folder = folder()?;
    // SAFETY: plain calls on live objects of this thread's apartment.
    unsafe {
        let task = match folder.GetTask(&BSTR::from(name)) {
            Ok(task) => task,
            Err(e) if is_missing(&e) => return Ok(None),
            Err(e) => return Err(e),
        };
        Ok(Some(Found::new(task.Enabled()?.as_bool(), &String::from_utf16_lossy(&task.Xml()?))))
    }
}

/// Opens `exe` with `arguments` when this account signs in, in place of what
/// its task did before.
pub fn register(exe: &Path, arguments: &str) -> Result<()> {
    let _com = ComGuard::new();
    let sid = sid()?;
    let none = VARIANT::default();
    // SAFETY: as in `find`.
    unsafe {
        folder()?.RegisterTask(
            &BSTR::from(name(&sid)),
            &BSTR::from(definition(exe, arguments, &sid)),
            TASK_CREATE_OR_UPDATE.0,
            &none,
            &none,
            TASK_LOGON_INTERACTIVE_TOKEN,
            &VARIANT::from(access(&sid).as_str()),
        )?;
    }
    Ok(())
}

/// Removes this account's task, if there is one.
pub fn remove() -> Result<()> {
    let _com = ComGuard::new();
    let name = name(&sid()?);
    let folder = match folder() {
        Ok(folder) => folder,
        // A Task Scheduler that doesn't run opens nothing either.
        Err(e) => {
            tracing::warn!(error = %e, "can't reach Task Scheduler");
            return Ok(());
        }
    };
    // SAFETY: as in `find`.
    match unsafe { folder.DeleteTask(&BSTR::from(name), 0) } {
        Err(e) if !is_missing(&e) => Err(e),
        _ => Ok(()),
    }
}

fn is_missing(e: &Error) -> bool {
    e.code() == ERROR_FILE_NOT_FOUND.to_hresult()
}

fn sid() -> Result<String> {
    current_user_sid().ok_or_else(|| Error::new(E_FAIL, "no account"))
}

fn folder() -> Result<ITaskFolder> {
    let here = VARIANT::default();
    // SAFETY: as in `find`; empty arguments mean this PC and this account.
    unsafe {
        let service: ITaskService = CoCreateInstance(&TaskScheduler, None, CLSCTX_INPROC_SERVER)?;
        service.Connect(&here, &here, &here, &here)?;
        service.GetFolder(&BSTR::from("\\"))
    }
}

/// All accounts' tasks share one folder.
fn name(sid: &str) -> String {
    format!("Nectarlink Start {sid}")
}

/// Who may change the task: SYSTEM, administrators and the account itself,
/// which otherwise couldn't once NectarLink ran as administrator and made it.
fn access(sid: &str) -> String {
    format!("D:(A;;FA;;;SY)(A;;FA;;;BA)(A;;FA;;;{sid})")
}

/// With no more rights than the account's programs have, on battery too, and
/// for as long as it runs. Unless it says so a task runs at a low priority.
/// Only 4 is that of a program opened by hand: with 5, Windows takes its
/// memory away first.
fn definition(exe: &Path, arguments: &str, sid: &str) -> String {
    let escape = |text: &str| text.replace('&', "&amp;").replace('<', "&lt;").replace('>', "&gt;");
    let (exe, arguments) = (escape(&exe.to_string_lossy()), escape(arguments));
    format!(
        r#"<?xml version="1.0" encoding="UTF-16"?>
<Task version="1.2" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
  <RegistrationInfo>
    <Description>Opens NectarLink when you sign in. Turn it off in NectarLink: Settings, General, Start with Windows.</Description>
  </RegistrationInfo>
  <Triggers>
    <LogonTrigger><Enabled>true</Enabled><UserId>{sid}</UserId><Delay>{DELAY}</Delay></LogonTrigger>
  </Triggers>
  <Principals>
    <Principal id="Author"><UserId>{sid}</UserId><LogonType>InteractiveToken</LogonType><RunLevel>LeastPrivilege</RunLevel></Principal>
  </Principals>
  <Settings>
    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
    <Priority>4</Priority>
  </Settings>
  <Actions Context="Author">
    <Exec><Command>"{exe}"</Command><Arguments>{arguments}</Arguments></Exec>
  </Actions>
</Task>"#
    )
}

#[cfg(test)]
mod tests {
    use super::*;

    const SID: &str = "S-1-5-21-1-2-3-1001";

    #[test]
    fn opens_this_copy_for_this_account_alone() {
        let xml = definition(Path::new(r"D:\Ana & Eva\<app>\nectarlink-desktop.exe"), "--minimized", SID);
        assert!(xml.contains(
            r#"<Command>"D:\Ana &amp; Eva\&lt;app&gt;\nectarlink-desktop.exe"</Command><Arguments>--minimized</Arguments>"#
        ));
        // Without its account, the trigger is everyone's signing in, which takes an administrator.
        assert!(xml.contains(&format!("<LogonTrigger><Enabled>true</Enabled><UserId>{SID}</UserId>")));
        assert!(xml.contains(&format!("<Principal id=\"Author\"><UserId>{SID}</UserId>")));
        assert!(xml.contains("<RunLevel>LeastPrivilege</RunLevel>"));
        assert!(xml.contains("<Priority>4</Priority>"));
    }

    #[test]
    fn tells_this_copy_from_another() {
        let opens = |definition: &str, exe: &str| Found::new(true, definition).opens(Path::new(exe));
        let exe = r"D:\Ana & Eva's\<app>\nectarlink-desktop.exe";
        let ours = definition(Path::new(exe), "--minimized", SID);
        assert!(opens(&ours, exe));
        assert!(opens(&ours, &exe.to_lowercase()));
        assert!(!opens(&ours, r"D:\nectarlink-desktop.exe"));
        // As Windows may write it back.
        let back = ours.replace("\"D:", "&quot;D:").replace("exe\"", "exe&quot;").replace('\'', "&apos;");
        assert!(opens(&back, exe));
        assert!(!opens("<Task></Task>", exe));
    }

    #[test]
    fn knows_a_task_of_an_earlier_version() {
        let now = definition(Path::new(r"C:\nectarlink-desktop.exe"), "--minimized", SID);
        assert!(!Found::new(true, &now).outdated);
        assert!(Found::new(true, &now.replace(DELAY, FORMER_DELAY)).outdated);
        // A delay the user chose is theirs.
        assert!(!Found::new(true, &now.replace(DELAY, "PT1M")).outdated);
    }
}
