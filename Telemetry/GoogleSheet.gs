/**
 * Receives the playtest data from the game and puts it in this Google Sheet.
 * README.md explains how to set it up. The field names come from SessionRecord.cs.
 *
 * Tabs, made automatically:
 *   Sessions      one row per session
 *   Distractions  one row per distraction
 *   Popularity    made with the menu "Playtest > Update popularity"
 */

const SESSIONS = 'Sessions';
const DISTRACTIONS = 'Distractions';
const POPULARITY = 'Popularity';

// [column title, the value, 'text' if Google must not turn it into a number]
// Add new columns at the end, or delete the tab first: the titles are only written once.
const SESSION_COLUMNS = [
  ['Session ID', s => s.sessionId, 'text'],
  ['Revision', s => s.revision],
  ['Player', s => s.playerCode, 'text'],
  ['PC', s => s.installId, 'text'],
  ['Test?', s => s.isTest],
  ['Started', s => s.startedAt],
  ['Last recorded', s => s.endedAt],
  ['Time zone', s => s.utcOffset, 'text'],
  ['Status', s => s.status],
  ['Focus min', s => s.focusMinutes],
  ['Break min', s => s.breakMinutes],
  ['Cycles planned', s => s.plannedCycles],
  ['Cycles done', s => s.completedCycles],
  ['Focused %', s => s.focusPercent],
  ['Focused (min)', s => toMinutes(s.focusedSeconds)],
  ['Distracted (min)', s => toMinutes(s.distractedSeconds)],
  ['On break (min)', s => toMinutes(s.breakSeconds)],
  ['Longest focus (min)', s => toMinutes(s.longestFocusSeconds)],
  ['Distractions', s => s.distractionCount],
  ['Level', s => s.level],
  ['Hero', s => s.hero],
  ['Hat', s => s.hat],
  ['Ducks', s => s.ducks.join(', ')],
  ['Hordes reached', s => s.hordesReached],
  ['Bosses beaten', s => s.bossesBeaten],
  ['Game version', s => s.gameVersion, 'text']
];

const DISTRACTION_COLUMNS = [
  ['Session ID', (s, d) => s.sessionId, 'text'],
  ['Player', (s, d) => s.playerCode, 'text'],
  ['Test?', (s, d) => s.isTest],
  ['Started', (s, d) => d.startedAt],
  ['Minutes into session', (s, d) => d.minutesIntoSession],
  ['Cycle', (s, d) => d.cycle],
  ['Seconds', (s, d) => d.seconds],
  ['Reason', (s, d) => d.reason]
];

/** The game calls this every time it sends a session. */
function doPost(e) {
  const lock = LockService.getScriptLock();

  try {
    // Two testers can send at the same moment, and must not write on the same row.
    lock.waitLock(20000);
    saveSession(JSON.parse(e.postData.contents));
    return reply({ ok: true });
  } catch (error) {
    return reply({ ok: false, error: String(error) });
  } finally {
    lock.releaseLock();
  }
}

/** Open the web app link in a browser to see if it works. */
function doGet() {
  return reply({ ok: true, message: 'The playtest sheet is ready.' });
}

function reply(data) {
  return ContentService.createTextOutput(JSON.stringify(data)).setMimeType(ContentService.MimeType.JSON);
}

function saveSession(session) {
  if (!/^[0-9a-f]{32}$/.test(session.sessionId)) throw new Error('This is not a session.');

  const sessions = getTab(SESSIONS, SESSION_COLUMNS);
  const distractions = getTab(DISTRACTIONS, DISTRACTION_COLUMNS);
  const oldRow = findRows(sessions, session.sessionId)[0];

  // The same session is sent several times while it's played. An older version can arrive last.
  if (oldRow && sessions.getRange(oldRow, 2).getValue() >= session.revision) return;

  deleteRows(distractions, findRows(distractions, session.sessionId));
  writeRows(distractions, distractions.getLastRow() + 1,
    session.distractions.map(d => DISTRACTION_COLUMNS.map(column => safe(column[1](session, d)))));

  // Last, so that a session that failed halfway is written completely the next time.
  writeRows(sessions, oldRow || sessions.getLastRow() + 1,
    [SESSION_COLUMNS.map(column => safe(column[1](session)))]);
}

function getTab(name, columns) {
  const file = SpreadsheetApp.getActiveSpreadsheet();
  const existing = file.getSheetByName(name);
  if (existing) return existing;

  const tab = file.insertSheet(name);

  columns.forEach((column, i) => {
    if (column[2] === 'text') tab.getRange(1, i + 1, tab.getMaxRows()).setNumberFormat('@');
    if (column[0] === 'Started' || column[0] === 'Last recorded') {
      tab.getRange(1, i + 1, tab.getMaxRows()).setNumberFormat('yyyy-mm-dd hh:mm:ss');
    }
  });

  tab.getRange(1, 1, 1, columns.length).setValues([columns.map(column => column[0])]).setFontWeight('bold');
  tab.setFrozenRows(1);
  return tab;
}

/** The row numbers where the first column is this session. */
function findRows(tab, sessionId) {
  const lastRow = tab.getLastRow();
  if (lastRow < 2) return [];

  const rows = [];
  tab.getRange(2, 1, lastRow - 1, 1).getDisplayValues().forEach((value, i) => {
    if (value[0] === sessionId) rows.push(i + 2);
  });
  return rows;
}

/** From the bottom up, because deleting a row moves the ones below it. */
function deleteRows(tab, rows) {
  let end = rows.length - 1;

  while (end >= 0) {
    let start = end;
    while (start > 0 && rows[start - 1] === rows[start] - 1) start--;

    tab.deleteRows(rows[start], end - start + 1);
    end = start - 1;
  }
}

function writeRows(tab, firstRow, values) {
  if (values.length === 0) return;

  const missing = firstRow + values.length - 1 - tab.getMaxRows();
  if (missing > 0) tab.insertRowsAfter(tab.getMaxRows(), missing);

  tab.getRange(firstRow, 1, values.length, values[0].length).setValues(values);
}

/** Anyone with the link can send text, and text that starts with = would run as a formula. */
function safe(value) {
  return typeof value === 'string' && /^[=+\-@]/.test(value) ? "'" + value : value;
}

function toMinutes(seconds) {
  return Math.round(seconds / 6) / 10;
}

// ---------- The "Playtest" menu in the sheet ----------

function onOpen() {
  SpreadsheetApp.getUi().createMenu('Playtest').addItem('Update popularity', 'updatePopularity').addToUi();
}

/** Counts how many sessions used each level, hero, hat and duck. Test sessions don't count. */
function updatePopularity() {
  const sessions = getTab(SESSIONS, SESSION_COLUMNS);
  const rows = sessions.getDataRange().getValues();
  const titles = rows.shift();
  const played = rows.filter(row => row[titles.indexOf('Test?')] !== true);
  const result = [['Type', 'Name', 'Sessions', 'Times picked']];

  [['Level', 'Level'], ['Hero', 'Hero'], ['Hat', 'Hat'], ['Duck', 'Ducks']].forEach(([type, title]) => {
    const counts = new Map();

    played.forEach(row => {
      const names = String(row[titles.indexOf(title)]).split(', ').filter(name => name !== '');

      names.forEach((name, i) => {
        const count = counts.get(name) || { sessions: 0, picked: 0 };
        count.picked++;
        if (names.indexOf(name) === i) count.sessions++; // three of the same duck is still one session
        counts.set(name, count);
      });
    });

    [...counts.entries()]
      .sort((a, b) => b[1].picked - a[1].picked)
      .forEach(([name, count]) => result.push([type, name, count.sessions, count.picked]));
  });

  const file = SpreadsheetApp.getActiveSpreadsheet();
  const tab = file.getSheetByName(POPULARITY) || file.insertSheet(POPULARITY);
  tab.clearContents();
  tab.getRange(1, 1, result.length, 4).setValues(result);
  tab.getRange(1, 1, 1, 4).setFontWeight('bold');
}
