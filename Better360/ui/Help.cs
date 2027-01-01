using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace Better360
{
    // The text behind the Info button of every page. "# " starts a heading, "a | b" is a name with its explanation, everything else is a paragraph.
    public static class Help
    {
        const string Words = "ISO | A copy of a whole game disc in one big file.\nGOD game | \"Games on Demand\": a game in the form that starts from the Xbox hard drive or a USB stick, without a disc.\nPackage | One Xbox file with a save, DLC, arcade game or profile inside. Usually it has a long name and no ending.\nGame ID | Eight letters and numbers that stand for a game, such as 4D5307E6 for Halo 3. Also called Title ID.\n";
        const string Modded = "Your Xbox must be modified (RGH or JTAG) for games, unlocked content and changed files to work.";

        public static string For(Page p)
        {
            if (p == Shell.Home) return @"Better360 has a tool for every job around the Xbox 360. This page helps you find the right one.
# The easy way
Drag a file | Drop any file or folder on this window. The right tool opens by itself.
Search box | Type what you want to do, for example unlock, iso, cover or gamertag, and click the result.
Open files, Open folder | The same as dragging, but with a normal Windows window to choose from.
# Which page do I need?
I have an ISO and want to play it from the hard drive | Make GOD games
I want to see what is inside an ISO, unpack it or burn it | Game discs (ISO)
I have DLC, arcade games or saves and want them on my Xbox | My Xbox files
I want clothes for my avatar | Avatar Gallery
A game asks for an update, or has bugs | Game updates
I want nice covers in the Aurora menu | Game covers (Aurora)
I want to change my gamertag or achievements | Gamer profiles
I want to copy something to or from my Xbox | Files on my Xbox
# Do this first
Open Settings and enter the IP address of your Xbox. Then Better360 can send files to it over your home network.
# Good to know
Back at the top left brings you to where you were before. The side buttons of your mouse do the same: one goes back, the other goes forward.
Every page has an Info button at the top right. The F1 key does the same. The line at the bottom shows what the app is doing, and Stop ends it.
" + Modded;

            if (p == Shell.God) return @"This page turns an ISO into a GOD game. A GOD game starts from the hard drive or USB stick of your Xbox, so you do not need the disc.
# How to do it
1. Add games | Click it and choose one or more ISO files, or drag them into the list.
2. Choose folder | Where the finished games are saved on this PC. A folder is filled in for you, so you can leave it.
3. Make GOD games | Starts the work. It takes a few minutes for each game. Your ISO files are not changed.
After that a green box tells you how to get the games onto your Xbox.
# The other buttons
Change name or picture | Use it when the name or picture of a game is wrong or missing. Click the game first.
Remove from list | Takes the game out of the list. The ISO file stays on your PC.
Send to my Xbox | Appears when the games are ready. Copies them over the network to the right place. Enter the address of your Xbox in Settings first.
Open the folder | Shows the finished games, so you can copy them to a USB stick or hard drive.
# More options
Normal | The right choice for nearly everyone.
Smallest | Use it when your Xbox drive is nearly full. Takes longer and needs extra free space on this PC while it works.
Exact copy | Use it only when a game made with Normal does not start.
Send the games to my Xbox when they are ready | Sends them without asking again. Good for a long list.
Only unpack the games into folders | Makes no GOD games. It takes the files out of the ISOs, for people who play from a folder with default.xex.
# If something goes wrong
Not an Xbox game disc | The file is damaged or is not an Xbox game.
Already converted | This game is already in the folder. Delete the old one or choose another folder.
Not enough space | Choose a folder on another drive, or free some space.
A game with 2 discs | Add both ISO files. Then open My Xbox files, tick both games and use More, Set up games with several discs.
# What the words mean
" + Words + Modded;

            if (p == Shell.Library) return @"This page lists the Xbox files on your PC with their real names. Use it to unlock them, sort them and send them to your Xbox.
# How to do it
1. Choose folder | Pick the folder with your Xbox files, or drag files here.
2. Tick the files | Click the small boxes. ""Tick files"" can tick many at once.
3. Click a button at the bottom | It is done for all ticked files.
# The buttons at the bottom
Send to my Xbox | Copies the files over the network into the right folders. Use it when you want to play or use them.
Unlock | Use it when an arcade game only runs as a trial, or DLC or avatar items are not accepted.
Repair and sign | Use it when your Xbox calls a file damaged, or when a save belongs to another profile. A save needs your own Profile ID.
Sort into folders | Copies or moves the files into tidy folders, for example one folder for each game.
Rename files | Turns long, unreadable file names into the name of the game, or back again.
# Under More
Save list for Excel | Saves the list as a table.
Set up games with several discs | For GOD games with 2 or more discs. Tick all discs of the game first. Then your Xbox can change discs by itself (needs the DiskSwapper plugin).
Check files for damage | Tests if the files are complete. Changes nothing.
Delete files | Deletes the ticked files from this PC for good.
# The rest of the page
Include subfolders | Also looks into folders inside your folder.
Group by type | Puts games, DLC and saves under their own heading.
Search | Shows only the files that contain your words.
Double-click a file | Opens it in the tool that can change it.
Right side | Shows the details of the file you clicked. You can change its name there.
# What the words mean
Locked | The file works only for the person who bought it.
Unlocked | It works on every modified Xbox.
Console | A file made by an Xbox, such as a save.
" + Words + Modded;

            if (p == Shell.Gallery) return @"This page shows avatar clothes and items with pictures and puts them into a folder for your Xbox.
# How to do it
1. Settings | At the bottom left. Enter your XUID (the number of your profile), an output folder and the folder with your avatar items. You do this only once.
2. Find items | Choose a game on the left, a kind such as Hats at the top, or type in the search box.
3. Install | Click it on one item, or click several pictures and then Install selected.
4. Copy to your Xbox | The line at the bottom tells you which folder to copy and where to.
# The buttons
Fits | Shows items for male or female avatars.
Show | Shows all items, or only those you do or do not have yet.
Group by | Changes the order of the list.
Select all shown, Select group | Selects many items at once. Click again to unselect them.
Clear selection | Unselects everything, also items that are not shown now.
Reset filters | Shows everything again.
Uninstall | Deletes the finished item from the output folder. Your collection keeps it.
Open a drive or folder | Shows the avatar items on a USB stick or in another folder, so you can remove them.
New (in Settings) | Makes a new folder ID. Use it when a folder is full or belongs to another profile.
# Good to know
Your Xbox shows at most 1,023 items for one profile. The bar at the bottom shows how many are used.";

            if (p == Shell.Package) return @"This page opens one Xbox file, such as a save, DLC or arcade game, and lets you change what is in it.
# How to do it
1. Open a file | Choose it, or drag it here.
2. Change something | On one of the three tabs.
3. Save | Writes the changes and signs the file, so your Xbox accepts it. Save as a new file keeps the old one.
# Tab: Files inside
Add files, Add folder, New folder | Puts something new into the file.
Unpack | Copies files out of it to your PC. ""Pictures only"" is useful for nxeart files.
Replace | Swaps one file for another, for example a changed save.
Rename, Delete | Changes or removes a file inside. Nothing happens to the real file until you press Save.
Double-click | Opens a folder. Click a picture to see it on the right.
# Tab: Name and picture
Change the name, text and pictures that your Xbox shows. The IDs say which game, profile and console the file belongs to. Leave them as they are when you are not sure.
# Tab: Lock and signing
Sign as | Leave it on ""Same as before"".
Remove all IDs | Use it before you give a save to someone else, so they cannot see your console and profile numbers.
New IDs | Use it to make a save from someone else yours: enter your own Profile ID.
Remember these | Keeps your IDs, so you do not have to type them again.
Unlock | Makes an arcade game, DLC or avatar item work for everyone on the console.
Lock again | Takes the unlock away.
Check for damage | Tests the file. Saving it repairs the check numbers.
Keep a copy | Leaves the old file next to the new one with .bak at the end. Leave this on.
# New
Makes an empty file that you fill yourself, for example your own theme. This is for advanced users.
# What the words mean
CON | A file made by an Xbox, such as a save or profile.
LIVE, PIRS | Files that come from Microsoft, such as DLC and updates.
" + Modded;

            if (p == Shell.Profile) return @"This page changes a gamer profile: its name, its achievements and its list of games.
# How to do it
1. Get the profile | Sign out on your Xbox first. Copy the file that starts with E0 to your PC, for example with Files on my Xbox. It is in Content, in a folder with the same name.
2. Open profile | Choose that file.
3. Make a backup | Click it before you change anything.
4. Change and save | Click Save profile, then copy the file back to the same place.
# Tab: Account
Gamertag | The name of the profile, up to 15 letters and numbers.
Xbox Live profile | Tick it to make the profile look like an online profile. Some games and items ask for one.
XUID | The number of the profile. Online profiles start with 0009, offline profiles with E.
Ask for a pass code | Four buttons that must be pressed to sign in. Untick it to remove a forgotten code.
Gamer card | Your name, motto, place and text.
IDs of the file | Leave these as they are when you are not sure.
# Tab: Games and achievements
Click a game to see its achievements. Click one or more achievements, then a button.
Unlock | Unlocks them without a date, as if you were offline.
Unlock with date | Unlocks them with the date in the box, as if you were online.
Lock again | Takes them away.
Unlock all games | Unlocks everything in the profile.
Add games | Adds games you never played. Needs .gpd files.
Export game data | Saves the .gpd file of the game.
# Careful
Never go online on Xbox Live with changed achievements. Microsoft can reset the gamerscore or ban the console.";

            if (p == Shell.Discs) return @"This page is for ISO files, which are copies of game discs. To play an ISO from the hard drive, use Make GOD games instead.
# Tab: Open a game
Open a game | Shows the files on the disc. It opens ISO files and finished GOD games.
Unpack everything | Copies all files into a folder. Use it to play from a folder with default.xex, or to change files.
Unpack selected | Copies only the files you clicked.
Skip the Xbox update folder | Leave it on. This folder is not needed, and it could update your modified Xbox by mistake.
Make a GOD game | Takes this ISO to the page Make GOD games.
Make an ISO | Turns a GOD game back into an ISO, or copies the game part of a full disc copy.
Make a smaller ISO | The same, but without the empty space on the disc.
# Under More
Replace a file | Swaps a file in the ISO for one with exactly the same size. For modders.
Check a GOD game for damage | Use it when a GOD game does not start or stops in the middle.
Repair a GOD game | Only for GOD games that you changed on purpose. If copying damaged it, copy it again.
# Tab: Make an ISO from a folder
Choose the folder that holds default.xex and click Make ISO. Use it when you have an unpacked game and want an ISO.
# Tab: Check and burn to DVD
For people who play burned discs in an Xbox with a flashed drive. You do not need it for GOD games.
Start check | Checks with abgx360 if the ISO is good. It changes your file only if you allow it under Advanced options.
Burn to DVD | Opens ImgBurn. You need a .dvd file next to the ISO; the check makes one.
# What the words mean
" + Words;

            if (p == Shell.Updates) return @"This page finds updates for your games. Updates remove errors, and some DLC needs them.
# How to do it
1. Search | Type the name of the game and click Search. Then click the game on the left.
2. Choose the update | Click the one with the highest version. ""✓ Your disc"" marks those that fit your game.
3. Put on my Xbox | Sends it over the network to the right place. Or use Save to this PC.
# The buttons
Find by my game file | The safest way. Choose your ISO, GOD game or default.xex, and the page marks the update that fits.
Find by DVD | The same with a game disc in the drive of this PC. Works only with a few drives.
Save to this PC | Downloads the update into a folder.
# What the words mean
Media ID | Eight letters and numbers that stand for your exact version of the disc. The update must have the same Media ID, or it does not work.
Version | A higher number is newer. You need only the newest.
# Good to know
Updates come from the website xboxunity.net. Only the name or ID of the game is sent there.";

            if (p == Shell.Aurora) return @"This page makes the pictures that Aurora shows for a game. Aurora is a menu for modified Xboxes. You only need this page if you use it.
# The easiest way
1. Tab ""My games"" | On the right. Click Load my games and double-click a game. Aurora must be running.
2. Tab ""Find pictures"" | Click Find covers or Find other pictures. Double-click a picture to use it.
3. Send to my Xbox | At the bottom. Then restart Aurora.
# The buttons
Choose, Save, Remove | Use your own picture, save the picture to your PC, or take it away.
Add screenshots | Up to 20 pictures from the game.
Open | Opens picture files of Aurora (.asset) or FreeStyle Dash.
Save to folder | Saves the pictures as files for Aurora, so you can copy them yourself.
Save as one file | Puts all pictures into one file, as a backup.
Start empty | Starts without pictures.
Smaller files | Leave it on. Turn it off only if a picture looks bad.
# Good to know
You can drag pictures straight onto the boxes. They get the right size by themselves.";

            if (p == Shell.Theme) return @"This page makes your own theme for Aurora, the menu for modified Xboxes. You choose the colours, a background and sounds, and Better360 does the rest. You need no other program.
# How to do it
1. Take from my Xbox | Shows the skins on your Xbox. Choose one you like: your theme is made from it. Your Xbox must be on and show Aurora.
2. Choose your colours | Click One colour for everything for a quick new look, or click single colours to change them one by one.
3. Choose picture | Puts your own picture behind the menu. You can skip this.
4. Choose sounds | Puts your own music and sounds into the menu. You can skip this.
5. Send to my Xbox | Gives your theme its name and copies it to your Xbox.
Then, on your Xbox | Press B in Aurora, choose Skin, then Change, and pick your theme. Restart Aurora.
# The buttons
Open from this PC | Use it if you already have a skin, an .xzp file.
Text, Box, Line, Fade | What the colour is mostly used for. Text 1 is the text colour used most.
When Aurora starts | Plays once while Aurora loads.
Music in the menu | Plays again and again while you are in the menu.
Moving in the menu, Pressing A | Short sounds of the buttons.
Play, Choose, No sound | Listen to a sound, use your own sound file, or take the sound away.
Undo all colours | Brings back the colours of the skin you started from.
Also change icons and pictures | Leave it on, so the icons match your colours. Turn it off if a picture looks wrong.
Save on this PC | Makes an .xzp file, to keep it or to share it with others.
# Good to know
The picture in step 3 is drawn from the files of the skin you opened. Choose another screen in the list above it, or click the picture to make it bigger. Games and other contents are examples or empty, because only your Xbox knows them.
The skin you started from is never changed. Always give your theme its own name.
If Aurora shows a black screen, open Files on my Xbox, go to /Game/Skins and delete your theme. If that does not work, use FTP or a USB stick to put the old skin back.
Music makes a theme bigger. If Aurora becomes slow or does not start, make the theme again without music.
This page changes colours, pictures and sounds. It does not move buttons or change animations.
To change single icons, save your theme and open it on the page Skins (XZP).";

            if (p == Shell.Xzp) return @"This page opens XZP files. They hold the pictures and layouts of an Xbox menu, called a skin. Only people who make or change skins need it.
# How to do it
1. Open | Choose the .xzp file. Click a picture in the list to see it.
2. Unpack everything | Copies the files into a folder, where you can change them.
3. Make from folder | Turns the folder into a new .xzp file. Then click Save.
# The buttons
Add files, Add folder | Puts files into the archive. Files with the same name are replaced.
Unpack selected | Copies only the files you clicked.
Rename, Duplicate, Delete | Changes the files in the list. The .xzp file changes when you save.
Save, Save as a new file | Writes the changes, or keeps the old file and makes another one.
Version 1, Version 3 | Nearly all skins use Version 3. Keep what the file had.";

            if (p == Shell.Console) return @"This page shows the files on your Xbox. It works over your home network.
# Before you start
Your Xbox must be on and show Aurora, FreeStyle Dash or XeXMenu. Enter its IP address in Settings. You do this only once.
# How to do it
1. Connect | Shows the drives of your Xbox. Hdd1 is the hard drive, Usb0 is a USB stick.
2. Open a folder | Double-click it. ""Go to"" jumps to the important places.
3. Copy | Drag files into the window, or use the buttons.
# The buttons
Copy to my Xbox | Copies files into the folder that is open now.
Copy to this PC | Copies the files you clicked to your PC. Use it for backups of saves and profiles.
New folder, Rename | Work like in Windows.
Delete | Removes files from your Xbox for good. Do not delete anything you do not know.
Show Xbox drives in Windows | Makes the drives appear in Windows. Needs FreeStyle Dash with its Samba server on.
# Good to know
To send games and DLC, My Xbox files is easier. It finds the right folder by itself.";

            if (p == Shell.Drives) return @"This page opens a hard drive or USB stick from an Xbox 360 that is connected to this PC. Windows itself cannot show these drives.
# How to do it
1. Connect the drive | Plug it into this PC. If Windows asks to format it, click Cancel. Formatting deletes everything.
2. Restart as administrator | Needed for hard drives. Windows asks for permission.
3. Find my Xbox drive | Opens the drive. Double-click Content to see your files.
# The buttons
Copy to this PC | Copies files from the Xbox drive. This is always safe.
Add files | Puts files into the folder that is open now.
Show real names | Shows the names of games and saves next to the long file names.
New folder, Rename, Replace, Delete | Change the drive at once. There is no undo.
# Under Backups
Back up whole drive | Copies the complete drive into one file. Do this before you change anything. It needs as much space as the drive is big and can take hours.
Restore a backup | Writes a backup file onto the drive. Everything that is on the drive now is lost.
Open a backup file | Shows the files in a backup without the drive.
# Good to know
Use Files on my Xbox if your Xbox is on the network. It is easier and safer than taking the drive out.";

            if (p == Shell.Extras) return @"Two small tools that are rarely needed.
# Tab: Game data viewer
Open a .gpd file | Shows the achievements, settings and pictures that a game keeps in a profile. It changes nothing. Click a picture to save it. To change achievements, use Gamer profiles.
# Tab: Music from my Xbox
Choose songs | Songs that you copied from a CD to your Xbox cannot be played on a PC. This turns them into normal WMA music files. First copy the songs from the Xbox drive to your PC.";

            return @"Here you tell Better360 about your Xbox. You do this only once.
# My Xbox
IP address | The number of your Xbox in your home network, such as 192.168.1.20. Aurora shows it on its main screen, FreeStyle Dash in its settings.
Port, User name, Password | Leave them as they are. They are the same on nearly every Xbox: 21, xbox and xbox.
Send files to | Hdd1 is the hard drive. Enter Usb0 if you use a USB stick.
Save and test | Saves your entries and checks if your Xbox answers. It must be on and show Aurora, FreeStyle Dash or XeXMenu.
# My profile IDs (XUID)
Avatar items work only for the profiles in this list. Click Take from a profile, choose your profile file, and then Save.
# Console ID and signing key
Changed saves and profiles must be signed with a key. Better360 makes its own key on your PC, so there is nothing to download. Only a modified Xbox (RGH or JTAG) can accept it. A normal Xbox does not.
Console ID | The 12 digits that your Xbox shows under Settings, System, Console Settings, System Info. They are written into every file that you sign. As long as you enter nothing, they are zeros.
Take from a save | Reads the number from a save that was made on your Xbox. A save that somebody else signed has a different number, so compare it.
Browse | For experts: signs with the KV.bin of your own Xbox instead. Use it if your Xbox does not accept a file. Tools such as Simple 360 NAND Flasher or J-Runner can save it. Never share your KV.bin, it belongs to your console alone.
Use Better360's key | Stops using the KV.bin.
You do not need it for GOD games, DLC, avatar items or updates.
# Helper programs
These programs are made by other people. They are in the folder tools, next to the app. You use them at your own risk. Everything else works without them.
Add, Replace | Uses your own copy of the program. Choose its .exe file.
abgx360.exe | Needed for Check and burn to DVD, and Find by DVD.
ImgBurn.exe | Needed to burn a disc.
xextool.exe | Finds the real name and picture of a game in Make GOD games. Without it you can type the name yourself.
# Windows
Adds ""Open with Better360"" to the menu that you get with a right-click on a folder.";
        }

        public static void Show(Page p)
        {
            var s = new StackPanel();
            foreach (string raw in For(p).Split('\n'))
            {
                string line = raw.Trim();
                if (line == "") continue;
                TextBlock t;
                int bar = line.IndexOf(" | ", StringComparison.Ordinal);
                if (line.StartsWith("# ")) { t = Ui.Text(line.Substring(2), 16, true); t.Foreground = Ui.Green; t.Margin = new Thickness(0, 14, 0, 8); }
                else if (bar > 0)
                {
                    t = Ui.Text("", 14);
                    t.Inlines.Add(new System.Windows.Documents.Run(line.Substring(0, bar)) { FontWeight = FontWeights.SemiBold });
                    t.Inlines.Add(new System.Windows.Documents.LineBreak());
                    t.Inlines.Add(new System.Windows.Documents.Run(line.Substring(bar + 3)) { Foreground = Ui.Muted });
                    t.Margin = new Thickness(0, 0, 0, 10);
                }
                else { t = Ui.Text(line, 14); t.Margin = new Thickness(0, 0, 0, 10); }
                t.LineHeight = 20;
                s.Children.Add(t);
            }
            Ui.Dialog(p.Title, s, "Got it", null, 680, false);
        }
    }
}
