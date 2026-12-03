## Welcome

Please refer to the official [Xbox Live Tools documentation](https://docs.microsoft.com/gaming/xbox-live/test-release/tools/live-tools) site for further information.

The Microsoft Xbox Live Tooling API provides a way to:

* Reset a player's data in test sandboxes. Data includes achievements, leaderboards, stats and title history.
* Manage a title's global storage in test sandboxes.
* Manage a title's Xbox Live configuration.
* Sign in Xbox Live test accounts and manage their privileges and privacy settings.

To get access to Xbox Live services you must be a managed developer, enrolled in the [ID@Xbox](http://www.xbox.com/Developers/id) program or participating in the [Xbox Live Creators Program](https://aka.ms/xblcp). To learn more about these programs, please refer to the [developer program overview](https://docs.microsoft.com/windows/uwp/xbox-live/developer-program-overview).

## Repo Structure

* [/Microsoft.Xbox.Service.DevTools/](Microsoft.Xbox.Service.DevTools): Xbox Live tooling dll, contains code for talking to Xbox Live service tooling endpoints.
* [/CommandLine/](CommandLine): Command line executables for Xbox Live tooling.
* [/Tests/](Tests): Test code.

## Command Line Executable Usage:

Sign-in windows use the [Microsoft Edge WebView2 Runtime](https://go.microsoft.com/fwlink/p/?LinkId=2124703), which is
included with Windows 11 and current Windows 10. The WebView2 loader is embedded in the tools and extracted to the tool
cache folder on first sign-in.

### XblDevAccount.exe

This executable is used to signin/out dev accounts and to save the credentials to be used across other Xbox Live executables that require dev credentials. 

#### Usage

***signin:*** This command will pop up UI if needed. The last used account information will be saved for further use across all other executables.

```DOS
XblDevAccount.exe signin --name xxx 
```

***Success output example:***

```
Developer account {Name} has successfully signed in. 
    ID: {id}
    AccountID: {accountId}
    AccountType: {accountType}
    AccountMoniker: {accountMoniker}
    AccountSource: {accountSource}
```

***signout:*** This command will delete the last signed in account information, and clear up cached tokens.

```
XblDevAccount.exe signout
```

***Success output example:***
```
Developer account {Name} has successfully signed out.
```

--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------

### XblTestAccount.exe

XblTestAccount signs in an Xbox Live test account and caches the credential, so that later runs obtain a user token
without showing any UI. It also reads and changes the privileges, privacy settings and people lists of the signed in
account, which is the command line equivalent of the Privacy/Privilege, Follow/Block/Mute and People tabs in
XblTestAccountGui.

#### Usage

***signin:*** Signs in a test account and caches the credential. UI is only shown when there is no usable cached
credential, or when `--force` is passed.

```
XblTestAccount.exe signin --name xxx@xboxtest.com --sandbox XXXXXX.0 [--force]
```

***Success output example:***

```
Test account {UserName} has successfully signed in to sandbox {Sandbox}.
    Gamertag : {gamertag}
    XUID : {xuid}
    Sandbox : {sandbox}
    Age Group : {ageGroup}

Run "XblTestAccount --help" to see what you can do with this account.
```

***show:*** Displays who the signed in test account is. Other details, such as its privileges, have their own commands,
so that each command answers one question.

```
XblTestAccount.exe show [--json]
```

***Success output example:***

```
> XblTestAccount.exe show
Test account {UserName} is currently signed in.
    Gamertag : {gamertag}
    XUID : {xuid}
    Sandbox : {sandbox}
    Age Group : Adult
```

***signout:*** Deletes the last signed in test account information, and clears up cached test account tokens.

```
XblTestAccount.exe signout
```

***privilege:*** Shows the privileges of the signed in test account, or blocks and allows them. The action is required,
and the sandbox defaults to the one the account signed in to.

```
XblTestAccount.exe privilege show [--refresh] [--blocked] [--json]
XblTestAccount.exe privilege block <privilegenumber...>
XblTestAccount.exe privilege allow <privilegenumber...>
```

`privilege show` reports every privilege this tool knows the name of together with the state the account holds it in, so
one listing covers both the names and the states. Privileges are claims on the token, so it reports them as they were at
sign in; add `--refresh` to mint a new token and see them as they are now. Pass `--blocked` (`-b`) to report only the
restricted privileges, and `--json` (`-j`) to get the same data as parsable json.

***Success output example:***

```
> XblTestAccount.exe privilege show --refresh
Privileges for {gamertag} ({xuid}):
    185  Cross Network Play        Granted     (editable)
    189  Non-interactive Sessions  Restricted
    252  Comms (text and voice)    Restricted  (set with: privacy set CommunicateUsingTextAndVoice)
    254  Multiplayer Sessions      Restricted  (editable)
    ...

> XblTestAccount.exe privilege block 185
Restricting 185 (Cross Network Play) on {gamertag} ({xuid}).
Done. Run "XblTestAccount privilege show --refresh -b" for the privileges now restricted.
```

A privilege whose number this tool does not have a name for is reported as `(unknown)`, because the service mints new
numbers from time to time. A privilege the token names in neither claim is reported as `Not held`.

`block` and `allow` confirm the change and stop there, because the list they used to print came from the parental
service and so disagreed with `privilege show`: a privilege the service derives from a privacy setting is enforced
through the token claims and never appears in the parental list. `privilege show --refresh -b` is the way to read the
effective set.

Only **185 (Cross Network Play)** and **254 (Multiplayer Sessions)** can be blocked and allowed, matching what
XblTestAccountGui exposes; the tool refuses other numbers up front rather than letting the service reject them with a
bare HTTP 400. Privileges that the service derives from a privacy setting are changed through that setting instead:

| Privilege | Controlled by |
|---|---|
| 234 (Video Communications (People On My List)) | `privacy set CommunicateUsingVideo` |
| 247 (User Generated Content) | `privacy set AllowUserCreatedContentViewing` |
| 251 (Comms (People On My List)) | `privacy set CommunicateUsingTextAndVoice` |
| 252 (Comms (text and voice)) | `privacy set CommunicateUsingTextAndVoice` |

Any value other than `Everyone` restricts, so `PeopleOnMyList` restricts just as `Blocked` does.

The claims settle a little after a change, so a `privilege show --refresh` issued immediately afterwards may still report
the old value; repeat it after a moment.

***privacy:*** Shows the privacy settings of the signed in test account, or changes one of them. The action is required.
`show` reports every setting the service exposes with its current value, so it is also the way to discover the setting
names that `set` accepts. Setting names are matched without regard to case.

```
XblTestAccount.exe privacy show [--json]
XblTestAccount.exe privacy set <setting> <Everyone|PeopleOnMyList|Blocked>
```

***Success output example:***

```
> XblTestAccount.exe privacy show
Privacy settings for {gamertag} ({xuid}):
    AllowUserCreatedContentViewing     Everyone  (controls privilege 247)
    CommunicateDuringCrossNetworkPlay  Everyone
    CommunicateUsingTextAndVoice       Blocked   (controls privilege 252)
    ...

> XblTestAccount.exe privacy set CommunicateDuringCrossNetworkPlay Blocked
Setting CommunicateDuringCrossNetworkPlay to Blocked on {gamertag} ({xuid}).
CommunicateDuringCrossNetworkPlay is now Blocked.
```

A privacy setting is the account's own choice about who it shares with, whereas a privilege is a restriction the parental
service applies. A write is not immediately visible to a read, so the tool reads the value back until the change appears
and warns if it never does.

***people:*** Shows who the signed in test account follows, blocks and mutes, or changes those lists. This is the command
line equivalent of the Follow/Block/Mute and People tabs in XblTestAccountGui. The action is required.

```
XblTestAccount.exe people show [--following] [--blocked] [--muted] [--json]
XblTestAccount.exe people <follow|unfollow|friend|favorite|unfavorite|block|unblock|mute|unmute> <xuid...> [--file <file>]
```

`people show` reports every list unless one or more of `--following`, `--blocked` (`-b`) and `--muted` (`-m`) is passed.

The change actions take XUIDs on the command line, in a file passed with `--file` (`-f`), or both. A file is either a
plain list separated by spaces, commas or new lines, or a CSV export of test accounts from Partner Center, which is read
by its `Xuid` column. Repeated XUIDs and the signed in account's own XUID are skipped.

Large lists are sent in batches: 50 people per request for the social actions and 100 for block and mute. `follow`
waits 35 seconds between batches, `friend` waits 2 seconds, and block and mute changes wait 15 seconds, to stay inside
the service's rate limit; press Ctrl+C to stop between batches. The service lets an account follow no more than 500
people in 12 hours, so `follow` refuses a longer list up front, and block and mute changes refuse more than 500 people.
If the service times out on a block or mute change (HTTP 503), the list is read back for up to a minute to check whether
the change went through anyway. Following or friending someone removes the account's block on them, so `follow` and
`friend` skip anyone on the blocked list; `unblock` them first.

The service allows one block or mute change every 15 seconds and 5 every 5 minutes for each account, and rejected
requests count toward both. When scripting, run `block`, `unblock`, `mute` and `unmute` commands at least 60 seconds
apart. If the service throttles one with HTTP 429, wait 5 minutes before trying again.

***Success output example:***

```
> XblTestAccount.exe people show
People lists for {gamertag} ({xuid}):

Following (2):
    {xuid1}  favorite, follows back
    {xuid2}

Blocked (0):
    (none)

Muted (1):
    {xuid3}

> XblTestAccount.exe people mute {xuid2}
Muting 1 person as {gamertag} ({xuid}).
Done. Run "XblTestAccount people show --muted" to see the list.
It can take a moment for the change to show.
```

--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------

### XblPlayerDataReset.exe 

XblPlayerDataReset is used to reset a player's data in test sandboxes. Data includes achievements, leaderboards, stats and title history. An individual or group of accounts can be reset by its
email address, or to reset an account by XUID, first run XblDevAccount.exe to log in with a Partner Center account.

Resetting by email signs in each test account. Sign in UI is only shown for an account that has no cached credential yet,
so running `XblTestAccount.exe signin` once per account beforehand lets this run unattended.

#### Usage:
```
XblPlayerDataReset.exe --scid xxx --sandbox xxx [--xuid xxxx] [--user XXX@xboxtest.com] [--file path/to/file] [--delimiter ,]
```

***Success output example:***
```
Player data has been reset successfully.
```

***Error output example:***
```
An error occurred while resetting player data:
    Leaderboard reset contains error: {errorMessage}
```

### GlobalStorage.exe 
GlobalStorage.exe is used to manage title global storage in test sandboxes, before publish to RETAIL. XblDevAccount.exe signin is required to be called at least once before first use.

#### Usage:

***quota:*** Get title global storage quota information.

```
GlobalStorage.exe quota –scid xxx --sandbox xxx
```

***Success output example:***

```
Your global storage quota: used bytes {usedBytes}, total bytes {totalBytes}
```

***list:*** Gets a list of blob meta-data under a given path for the title global storage.

```
GlobalStorage list --scid xxx --max-items 10 --path path --sandbox xxx
```

***Success output example:***

```
Total 12 items found, Displaying item 0 to 12
        test.txt,       Config,         2
        ...
        tool.zip,       Binary,         1874772
```

***delete:*** Deletes a blob from title storage.

```
GlobalStorage delete --scid xxx --blob-path foo\bar\blob.txt --sandbox xxx --type Json
```

***download:*** Downloads blob data from title storage.

```
GlobalStorage download --scid xxx --output c:\test.txt --blob-path \text.txt --sandbox xxx --type Json
```

***upload:*** Uploads blob data to title storage.

```
GlobalStorage upload --scid xxx --file c:\test.txt --blob-path \text.txt --sandbox xxx --type Json
```

### XblConfig.exe

XblConfig.exe is used to manage Xbox Live configuration data for games developed in Windows Dev Center, also known as Config as Source. See the [documentation](CONFIGASSOURCE.md) for usage guidelines.

## Contribute Back

Is there a feature missing that you'd like to see, or found a bug that you have a fix for? Or do you have an idea or just interest in helping out in building the library? Let us know and we'd love to work with you. For a good starting point on where we are headed and feature ideas, take a look at our [requested features and bugs](../../issues).  

[Contribute guidance](CONTRIBUTING.md)

Big or small we'd like to take your contributions back to help improve the Xbox Live PowerShell Module for everyone. 

## Having Trouble?

We'd love to get your review score, whether good or bad, but even more than that, we want to fix your problem. If you submit your issue as a Review, we won't be able to respond to your problem and ask any follow-up questions that may be necessary. The most efficient way to do that is to open a an issue in our [issue tracker](../../issues).  

### Xbox Live GitHub projects

* [Xbox Live Service API for C++](https://github.com/Microsoft/xbox-live-api)
* [Xbox Live Samples](https://github.com/Microsoft/xbox-live-samples)
* [Xbox Live Resiliency Fiddler Plugin](https://github.com/Microsoft/xbox-live-resiliency-fiddler-plugin)
* [Xbox Live Trace Analyzer](https://github.com/Microsoft/xbox-live-trace-analyzer)
* [Xbox Live Developer Tools](https://github.com/Microsoft/xbox-live-developer-tools)

This project has adopted the [Microsoft Open Source Code of Conduct](https://opensource.microsoft.com/codeofconduct/). For more information see the [Code of Conduct FAQ](https://opensource.microsoft.com/codeofconduct/faq/) or contact [opencode@microsoft.com](mailto:opencode@microsoft.com) with any additional questions or comments.
