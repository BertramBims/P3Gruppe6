# Playtest data

The game saves every session on the player's PC and sends it to a Google Sheet. If the player is offline, it is sent later.
Nothing is recorded before the player has agreed in the menu.

## Set up the Google Sheet (once, about 5 minutes)

1. Make a new Google Sheet. If your university account doesn't offer "Anyone" in step 5, use a private Google account.
2. In the sheet: **Extensions > Apps Script**.
3. Delete what is there, paste everything from [GoogleSheet.gs](GoogleSheet.gs), and save.
4. **Deploy > New deployment**. Click the gear and choose **Web app**.
5. **Execute as: Me**. **Who has access: Anyone**. Click **Deploy**.
6. Google asks for access, and warns that the app isn't verified, because you wrote it yourself. Choose **Advanced > Go to (your project)** and allow it.
7. Copy the **Web app URL**. It ends with `/exec`. Open it in a private browser window: it should say `"ok":true`.
8. In Unity, open `Assets/ScriptableObjects/TelemetrySettings` and paste the link in **Sheet Url**.

Play a short session in the editor. A row should appear, with **Test?** = TRUE.

**If you change the script later:** use **Deploy > Manage deployments > Edit > Version: New version**. A *new deployment* gets a new link, and games you already handed out would still use the old one.

## Before a playtest

- Replace the `PLACEHOLDER` text in the menu's consent screen with your own, and ask your supervisor what it must say.
- Build the game **after** pasting the link.
- Give every tester their own code (P01, P02, ...). Keep the list of who is who outside the sheet.

## Reading the data

| Tab | What |
|---|---|
| Sessions | One row per session. It's updated while they play. |
| Distractions | One row per distraction: when, how long, why. Use **Session ID** to find its session. |
| Popularity | Use the menu **Playtest > Update popularity** to count levels, heroes, hats and ducks. |

- **Status:** `finished`, `quit early`, or `in progress`. If it stays `in progress`, the game crashed or hasn't been opened since they quit.
- **Player** is the code they typed. **PC** is a random ID for the computer. Same player with different PCs: a new computer, or a typing mistake.
- **Started** is the player's own clock. Time on pause isn't counted in the minutes.
- **Test?** is TRUE for sessions in the Unity Editor or with the test timer on. Filter them away.
- **Reason** is what lasted longest during that distraction: `unapproved app`, `blocked website`, `looking away` or `no face seen`.

Names, app names, window titles and webcam pictures are never saved or sent.

## If a tester couldn't send

Ask them to click **Playtest** in the menu and then **Open data folder**, and send you the `Pending` folder.
Put the files in the same folder on your own PC and start the game: it sends them, with the tester's own code.

## If a tester wants their data deleted

Delete the rows with their code in both tabs, and ask them to delete their data folder. Otherwise a session that's still waiting could be sent again.

## Good to know

The link is in the game, so someone who digs it out could send fake rows. They can't read or delete anything.
