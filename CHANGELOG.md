# Changelog

## 0.1.12 - 2026-12-19

- Keep builds, tests, packaging, and release cleanup local by default.
- Publish the verified Windows package through GitHub Releases for app updates.

## 0.1.11 - 2026-12-16

- Clean up release build copies, extracted packages and superseded local ZIPs
  after verifying the public GitHub download. Keep the latest verified package,
  checksum and verification reports.

## 0.1.10 - 2026-12-16

- Align the manual update check status with the version text so both sit at the
  same height while checking and when the result appears.

## 0.1.9 - 2026-12-16

- Click the version line to check GitHub for updates immediately. The line
  highlights on hover and shows a short tooltip, then reports the result of
  the check beside the version.
- A manual check can show an update that was deferred earlier. Installation
  starts with Update and restart after verification and download. Update button
  labels are centered in both the notice and the update screen.
- The sign-in screen uses less vertical space so the full form fits in the
  normal window, including when an update notice is visible.

## 0.1.8 - 2026-12-16

- Choose a Codex model and reasoning level in Connection and Settings. The app
  lists the compatible models and levels reported by Codex and recommends
  GPT-6.2 Sol with Medium reasoning when available.
- Save the choice locally and restore it on startup. It applies to future exam
  creation, image analysis and open-answer grading requests.
- The connection line shows the active model and reasoning level and displays
  the recommendation in parentheses when the selection differs.

## 0.1.7 - 2026-11-26

- Quiet daily GitHub checks and verified background downloads. An idle home-screen
  notice offers Update and restart, with a one-day deferral and no exam interruption.
- Updates save work before closing, replace only allowlisted runtime files, and
  require a successful application startup before committing. A separate helper
  restores the previous version on copy or startup failure; interrupted transactions
  recover on the next launch. Materials, exams, student results, drafts and local
  Codex configuration remain in place.
- Downloaded ZIPs are deleted after staging. Temporary runtime backups, staging and
  the helper are removed after successful installation or rollback. An unfinished
  recovery retains its backup until restoration completes; existing user ZIPs are
  never removed. Update state lives separately under LocalAppData.
- Synthetic tests cover real helper processes, restart failure, interrupted copy
  and rollback, checksum and path validation, cleanup, and byte-for-byte data
  preservation. An isolated Hebrew preview needs no network or Codex calls.

## 0.1.6 - 2026-11-25

- Hebrew speech-bubble explanations for the five header buttons, shown after a
  short hover on the login/home screens only and hidden during other activities.

## 0.1.5 - 2026-11-25

- Header buttons share the available width in one row, including at the minimum
  window size. Longer Hebrew labels wrap within their buttons.

## 0.1.4 - 2026-11-25

- A Hebrew PDF exam workflow with exam name, class, school, source-file drop,
  progress preview, and repeatable creation without an application quantity cap.
- Printable questions with writing areas and blank tables, followed by a separate
  solution section. Every A4 page includes the reading-cat logo, a clickable
  project link and Codex attribution.
- Self-contained PDF export and native print, save-copy, open-file and open-folder
  actions. All managed print data stays under `מבחנים/מבחנים להדפסה`, outside
  student topic lists and progression. Interrupted work remains resumable.
- Native printing supports the default question-only range or all pages with
  solutions. Background-decoded images are detached from their original decoder
  before printing; a regression test covers XPS serialization across threads.

## 0.1.3 - 2026-11-25

- Shorter end-of-exam feedback: correct answers receive congratulations, hint-only
  deductions are explained separately, and partial answers show only the sections
  needing correction with the student's answer and the complete reference answer.
- Question wording and sources are available in collapsed details. Existing report
  comments can be simplified once through Codex without regrading or changing answers.
- Mouse-wheel scrolling continues through the exam page when the pointer is
  over a table or an answer field that cannot scroll further in that direction.
  Long answers retain their own scrolling, and horizontal table scrolling is preserved.

## Repository documentation - 2026-11-19

- Display the promotional flyer at the top of the README, linked to the Windows
  downloads page.
- Documentation-only publication; the application version and release timestamp
  remain unchanged.

## 0.1.2 - 2026-11-19

- A Hebrew wizard for adding a topic with only a name and general description,
  file drop, a Windows file picker, or direct copies into its draft folder.
- Automatic description creation, safe file copies, and resumable local drafts.
- The finish action prepares shared exam 1 through the existing source review
  and visual reading pipeline before making the topic available to students.
- Synthetic tests and an isolated wizard preview without Codex requests.

## 0.1.1 - 2026-11-19

- Name and branding: **החתול הסקרן** (Curious Cat), with the slogan
  **למידה מתוך סקרנות** and the existing reading cat artwork.
- A larger header logo beside the stacked application name and slogan.
- Consistent header button sizes and a connection indicator in the fixed footer.
- A fixed version strip with the version's update date and time in Israel.
- Version and timestamp metadata embedded in the executable and Windows file
  properties, rather than inferred from launch time or file modification time.
- Explicit owner approval for releases, PATCH-only version updates, and a clean
  portable Windows package that excludes school materials and student data.

## 0.1.0 - 2026-11-19

- Initial source publication of the Hebrew Windows learning application.
- Codex-based exams, short quizzes, guided practice, source reading and visual
  interpretation, material exclusion, feedback and student progress tracking.
- Application artwork and the licensed PDFium runtime included; school materials,
  generated exams, interpreted-source caches and student records excluded.
