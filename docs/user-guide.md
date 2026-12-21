**English** | [Русский](user-guide.ru.md)

# User guide

WebObserver checks web resources on a schedule and sends you an email when
something changes. You can track a file by its URL, a YouTube playlist, or a
single element on a web page, such as a product price.

- [Sign up and sign in](#sign-up-and-sign-in)
- [Tracked resources](#tracked-resources)
- [Adding a resource](#adding-a-resource)
- [Schedule](#schedule)
- [Resource page](#resource-page)
- [Email notifications](#email-notifications)
- [Language and theme](#language-and-theme)
- [FAQ](#faq)

## Sign up and sign in

Click "Sign up" and enter your name, email and a password (at least 8
characters). Notifications are sent to this email.

![Sign up](images/en/signup.png)

You are signed in automatically after signing up. Next time, use "Sign in".
A session lasts one hour, after that you need to sign in again. "Log out" in
the header ends the session.

## Tracked resources

After signing in you get to "My tracked resources". For each resource the
table shows:

- the template;
- the resource URL, plus the XPath for HTML elements. "Copy" copies the URL;
- when it was last checked and when it last changed;
- the schedule.

The search box matches the URL (and the playlist name), the filters narrow the
list by template and schedule.

![My tracked resources](images/en/home.png)

To stop tracking a resource, click "Delete" and confirm. The resource
disappears from the list and is no longer checked.

## Adding a resource

Click "+ Add resource", pick a template, fill in the fields, choose the check
frequency and click "Add". The text under the template tells you when an email
will be sent.

![Add resource](images/en/add-resource.png)

### File

Enter a direct link to a file, for example `https://example.com/price.pdf`.
WebObserver downloads the file and compares it with the previous version by its
SHA-256 checksum.

With "Save snapshots to storage" turned on, every version of the file is kept
and can be downloaded from the resource page.

### YouTube playlist

Enter a playlist link like `https://www.youtube.com/playlist?list=...`.
WebObserver remembers the list of videos and marks the ones that were added,
removed, changed or became unavailable (for example, deleted or made private).
The last known state of every video is kept: title, channel, description and
publish date.

### HTML element

Enter the page URL and the XPath of the element.

To get an XPath in the browser:

1. Right-click the part of the page you need and choose "Inspect".
2. The element is highlighted in the developer tools. Right-click it and choose
   Copy → Copy XPath.
3. Paste it into the XPath field.

An XPath copied by the browser is often long and breaks after small changes to
the page. A short XPath by id or class is more reliable:

| What to track | XPath |
|---|---|
| element with id `price` | `//*[@id='price']` |
| `span` with class `price` | `//span[@class='price']` |
| USD rate on cbr.ru | `//td[text()='USD']/following-sibling::td[3]` |

Keep in mind:

- if several elements match, the first one is tracked;
- JavaScript on the page is not executed. If a script fills in the value,
  WebObserver won't see it. An easy check: open the page source (Ctrl+U) and
  search for the text there;
- an email is sent only when the element's text changes. Markup-only changes
  (classes, attributes) show up in the history but don't trigger an email.

## Schedule

When adding a resource you can pick one of three frequencies:

| Frequency | When it runs | cron |
|---|---|---|
| Every day | at 00:00 UTC | `0 0 * * *` |
| Every week | on Sundays at 00:00 UTC | `0 0 * * 0` |
| Every month | on the 1st at 00:00 UTC | `0 0 1 * *` |

An HTML element is checked for the first time right after it is added, so a
wrong URL or XPath shows up immediately. Files and playlists are first checked
on schedule.

You can change the frequency on the resource page under "Check schedule". If
the resource was created through the API with some other cron expression, it
says "Unknown schedule".

## Resource page

Click the resource URL in the list. The page shows the resource information
(template, notification trigger, last check and last change), the schedule and
the observation history.

![Resource page](images/en/resource-page.png)

Each history entry is one check. "View snapshot" shows what the resource looked
like at that moment. If the entry has changes, there is also "View diff", which
compares it with the previous check.

![HTML element diff](images/en/html-diff.png)

For an HTML element the snapshot has three versions of the content:

- `textContent` — text only;
- `innerHTML` — the HTML inside the element;
- `outerHTML` — the whole element with its tags.

![HTML element snapshot](images/en/html-snapshot.png)

For a file the snapshot shows SHA-256, size and ETag. If snapshots are saved to
storage, there is an "Open stored file" link.

![File snapshot](images/en/file-snapshot.png)

For a playlist the page has an "Unavailable videos" section: the current state
of each video, its saved version and a "Search Web Archive" link to look for a
copy of the video.

## Email notifications

Emails go to the address you signed up with:

| Template | When an email is sent |
|---|---|
| File | the file content changed (SHA-256) |
| YouTube playlist | a video in the playlist became unavailable |
| HTML element | the element text changed, or the element appeared or disappeared |

There is no email after the first check, since there is nothing to compare
with yet. The email lists the template, the resource URL, the time and what
exactly changed.

![Change notification](images/email.png)

Turning emails off or choosing when they are sent is not supported yet.

When running locally, emails are not delivered to real mailboxes, they end up
in Mailpit: <http://localhost:8025>.

## Language and theme

The RU/EN button in the header switches the language, the sun button switches
between light and dark theme. Both are remembered in the browser.

## FAQ

**It says "Element not found".** Check the XPath in the browser: in the
developer tools, on the Elements tab, press Ctrl+F and paste the XPath, the
browser highlights the matches. If the browser finds the element and
WebObserver doesn't, it is most likely added by JavaScript.

**There is a change in the history but no email.** For an HTML element an email
is sent only when the text changes. For a file a new ETag or date doesn't
count, the content itself has to change.

**The resource hasn't been checked for a while.** The site may have been down
or returned an error. Such a check is not added to the history, WebObserver
retries it later.

**Can I track `localhost` or an address in a local network?** No, such
addresses are blocked for security reasons.
