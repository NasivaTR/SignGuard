# SignGuard

**Log every sign edit and block banned words, links and IP addresses, even when disguised.**

![RocketMod](https://img.shields.io/badge/RocketMod-LDM-2563eb?style=for-the-badge) [![Release](https://img.shields.io/github/v/release/NasivaTR/SignGuard?style=for-the-badge&color=16a34a)](https://github.com/NasivaTR/SignGuard/releases/latest) [![License](https://img.shields.io/badge/License-MIT-64748b?style=for-the-badge)](https://github.com/NasivaTR/SignGuard/blob/main/LICENSE)

[**Download**](https://github.com/NasivaTR/SignGuard/releases/latest) · [OpenMod version](https://github.com/NasivaTR/SignGuard.OpenMod)

## Features

- Catches spaced letters, leetspeak, colour tags, zero-width and look-alike characters.
- `Censor`, `Block` or `Clear`, with whitelist and custom regex rules.
- JSON audit log, Discord webhook, `/signtp` and `/signedit` for staff.
- Optional punishment command after repeated violations.

## Setup

1. Download the zip from [Releases](https://github.com/NasivaTR/SignGuard/releases/latest).
2. Copy `SignGuard.dll` to `U3DS/Servers/<Server>/Rocket/Plugins/`.
3. Restart the server, edit the files in `Plugins/SignGuard/`, then run `/rocket reload SignGuard`.

## Commands

| Command | Permission | What it does |
| --- | --- | --- |
| `/signguard add <word> [word\|prefix\|contains]` | `signguard.manage` | Adds or updates a banned word. |
| `/signguard remove <word>` | `signguard.manage` | Removes a banned word. |
| `/signguard list` | `signguard.manage` | Lists the rules. |
| `/signguard test <text>` | `signguard.manage` | Shows which rule would match. |
| `/signedit [#id] <text>` | `signguard.edit` | Edits a sign. |
| `/signtp <id>` | `signguard.teleport` | Teleports to a logged sign. |
| *(permission)* | `signguard.bypass` | Skips the filter. |
| *(permission)* | `signguard.ignorelog` | Edits are not logged. |

Permission example:

```xml
<!-- Staff only -->
<Permission Cooldown="0">signguard.manage</Permission>
<Permission Cooldown="0">signguard.edit</Permission>
<Permission Cooldown="0">signguard.teleport</Permission>
```

## Configuration

`SignGuard.configuration.xml`

```xml
<?xml version="1.0" encoding="utf-8"?>
<SignGuardConfiguration>
  <!-- Print startup and diagnostic logs -->
  <DebugMode>false</DebugMode>
  <!-- Send Discord embeds -->
  <EnableWebhook>false</EnableWebhook>
  <!-- Discord webhook URL -->
  <WebhookUrl />
  <!-- Write signguard-logs.json -->
  <LogToFile>true</LogToFile>
  <!-- Turn the filter on -->
  <FilterEnabled>true</FilterEnabled>
  <!-- Censor, Block or Clear -->
  <Action>Censor</Action>
  <!-- Block URLs and invites -->
  <BlockLinks>true</BlockLinks>
  <!-- Block IPv4 addresses -->
  <BlockIpAddresses>true</BlockIpAddresses>
  <!-- Punish repeat offenders -->
  <EnablePunishment>false</EnablePunishment>
  <!-- Violations before punishment -->
  <PunishmentThreshold>3</PunishmentThreshold>
  <!-- {player}, {steamid}, {count}. {player} becomes the Steam ID if the name could change the command; prefer {steamid} -->
  <PunishmentCommand />
  <!-- Reset the counter afterwards -->
  <ResetViolationsOnPunishment>true</ResetViolationsOnPunishment>
  <!-- Chat icon -->
  <ChatIconUrl>https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/72x72/1f6e1.png</ChatIconUrl>
  <!-- Mode: Word, Prefix or Contains -->
  <BannedWords>
    <BannedWord>
      <Word>badword</Word>
      <Mode>Word</Mode>
    </BannedWord>
    <BannedWord>
      <Word>prefixword</Word>
      <Mode>Prefix</Mode>
    </BannedWord>
  </BannedWords>
  <!-- Never filtered -->
  <Whitelist>
    <Word>safeword</Word>
    <Word>normal</Word>
  </Whitelist>
  <!-- Extra regex rules -->
  <CustomRegex />
  <!-- Character substitutions -->
  <LeetMap>
    <Mapping>
      <From>4</From>
      <To>a</To>
    </Mapping>
    <Mapping>
      <From>@</From>
      <To>a</To>
    </Mapping>
    <!-- also 3=e 1=i 0=o 5=s $=s 7=t 8=b 9=g -->
  </LeetMap>
  <!-- Sign IDs or GUIDs to skip -->
  <IgnoredSigns />
  <!-- Domains that stay allowed -->
  <AllowedDomains />
</SignGuardConfiguration>
```

## Translations

`SignGuard.en.translation.xml`

```xml
<?xml version="1.0" encoding="utf-8"?>
<Translations>
  <Translation Id="sign_blocked" Value="&lt;color=#ef4444&gt;&lt;b&gt;[SignGuard]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;Your sign edit was blocked. Blocked:&lt;/color&gt; &lt;color=#facc15&gt;&lt;b&gt;{0}&lt;/b&gt;&lt;/color&gt;" />
  <Translation Id="sign_censored" Value="&lt;color=#f59e0b&gt;&lt;b&gt;[SignGuard]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;Prohibited text was censored:&lt;/color&gt; &lt;color=#facc15&gt;&lt;b&gt;{0}&lt;/b&gt;&lt;/color&gt;" />
  <Translation Id="sign_cleared" Value="&lt;color=#ef4444&gt;&lt;b&gt;[SignGuard]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;Your sign text was cleared. Blocked:&lt;/color&gt; &lt;color=#facc15&gt;&lt;b&gt;{0}&lt;/b&gt;&lt;/color&gt;" />
  <Translation Id="cmd_usage" Value="&lt;color=#38bdf8&gt;&lt;b&gt;[SignGuard]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;Usage: /signguard &amp;lt;add|remove|list|test&amp;gt; ...&lt;/color&gt;" />
  <Translation Id="cmd_add_usage" Value="&lt;color=#38bdf8&gt;&lt;b&gt;[SignGuard]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;Usage: /signguard add &amp;lt;word&amp;gt; [word|prefix|contains]&lt;/color&gt;" />
  <Translation Id="cmd_invalid_mode" Value="&lt;color=#ef4444&gt;&lt;b&gt;[SignGuard]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;Invalid match mode&lt;/color&gt; &lt;color=#facc15&gt;&lt;b&gt;{0}&lt;/b&gt;&lt;/color&gt;&lt;color=#e2e8f0&gt;. Use word, prefix, or contains.&lt;/color&gt;" />
  <Translation Id="cmd_add_success" Value="&lt;color=#4ade80&gt;&lt;b&gt;[SignGuard]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;Added banned word&lt;/color&gt; &lt;color=#facc15&gt;&lt;b&gt;{0}&lt;/b&gt;&lt;/color&gt; &lt;color=#94a3b8&gt;({1})&lt;/color&gt;&lt;color=#e2e8f0&gt;.&lt;/color&gt;" />
  <Translation Id="cmd_add_updated" Value="&lt;color=#4ade80&gt;&lt;b&gt;[SignGuard]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;Updated banned word&lt;/color&gt; &lt;color=#facc15&gt;&lt;b&gt;{0}&lt;/b&gt;&lt;/color&gt; &lt;color=#94a3b8&gt;({1})&lt;/color&gt;&lt;color=#e2e8f0&gt;.&lt;/color&gt;" />
  <Translation Id="cmd_remove_usage" Value="&lt;color=#38bdf8&gt;&lt;b&gt;[SignGuard]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;Usage: /signguard remove &amp;lt;word&amp;gt;&lt;/color&gt;" />
  <Translation Id="cmd_remove_success" Value="&lt;color=#4ade80&gt;&lt;b&gt;[SignGuard]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;Removed banned word&lt;/color&gt; &lt;color=#facc15&gt;&lt;b&gt;{0}&lt;/b&gt;&lt;/color&gt;&lt;color=#e2e8f0&gt;.&lt;/color&gt;" />
  <Translation Id="cmd_remove_not_found" Value="&lt;color=#f59e0b&gt;&lt;b&gt;[SignGuard]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;Banned word&lt;/color&gt; &lt;color=#facc15&gt;&lt;b&gt;{0}&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;was not found.&lt;/color&gt;" />
  <Translation Id="cmd_list_empty" Value="&lt;color=#94a3b8&gt;&lt;b&gt;[SignGuard]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;No banned words configured. Whitelist: {0}, CustomRegex: {1}.&lt;/color&gt;" />
  <Translation Id="cmd_list_header" Value="&lt;color=#38bdf8&gt;&lt;b&gt;[SignGuard]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;Banned words ({0}) | Whitelist: {1} | CustomRegex: {2}:&lt;/color&gt; &lt;color=#facc15&gt;{3}&lt;/color&gt;" />
  <Translation Id="cmd_test_usage" Value="&lt;color=#38bdf8&gt;&lt;b&gt;[SignGuard]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;Usage: /signguard test &amp;lt;text&amp;gt;&lt;/color&gt;" />
  <Translation Id="cmd_test_match" Value="&lt;color=#ef4444&gt;&lt;b&gt;[SignGuard Test]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;MATCHED&lt;/color&gt; &lt;color=#facc15&gt;&lt;b&gt;{0}&lt;/b&gt;&lt;/color&gt; &lt;color=#94a3b8&gt;[{1}]&lt;/color&gt; &lt;color=#e2e8f0&gt;| Normalized:&lt;/color&gt; &lt;color=#38bdf8&gt;{2}&lt;/color&gt;" />
  <Translation Id="cmd_test_clean" Value="&lt;color=#4ade80&gt;&lt;b&gt;[SignGuard Test]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;CLEAN | Normalized:&lt;/color&gt; &lt;color=#38bdf8&gt;{0}&lt;/color&gt;" />
  <Translation Id="signtp_usage" Value="&lt;color=#38bdf8&gt;&lt;b&gt;[SignGuard]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;Usage: /signtp &amp;lt;id&amp;gt;&lt;/color&gt;" />
  <Translation Id="signtp_not_found" Value="&lt;color=#ef4444&gt;&lt;b&gt;[SignGuard]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;No sign found for session ID&lt;/color&gt; &lt;color=#facc15&gt;&lt;b&gt;#{0}&lt;/b&gt;&lt;/color&gt;&lt;color=#e2e8f0&gt;.&lt;/color&gt;" />
  <Translation Id="signtp_success" Value="&lt;color=#4ade80&gt;&lt;b&gt;[SignGuard]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;Teleported to sign&lt;/color&gt; &lt;color=#facc15&gt;&lt;b&gt;#{0}&lt;/b&gt;&lt;/color&gt; &lt;color=#94a3b8&gt;({1:F1}, {2:F1}, {3:F1})&lt;/color&gt;&lt;color=#e2e8f0&gt;.&lt;/color&gt;" />
  <Translation Id="signedit_usage" Value="&lt;color=#38bdf8&gt;&lt;b&gt;[SignGuard]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;Usage: /signedit [#id] &amp;lt;text&amp;gt; (use &quot;&quot; to clear, \n for newline)&lt;/color&gt;" />
  <Translation Id="signedit_no_target" Value="&lt;color=#ef4444&gt;&lt;b&gt;[SignGuard]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;Look directly at a sign within 15m or specify a valid #id.&lt;/color&gt;" />
  <Translation Id="signedit_invalid_text" Value="&lt;color=#ef4444&gt;&lt;b&gt;[SignGuard]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;Unturned rejected that text (exceeds 230 UTF-8 bytes, 8 newlines, or invalid rich text).&lt;/color&gt;" />
  <Translation Id="signedit_success" Value="&lt;color=#4ade80&gt;&lt;b&gt;[SignGuard]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;Updated sign&lt;/color&gt; &lt;color=#facc15&gt;&lt;b&gt;#{0}&lt;/b&gt;&lt;/color&gt;&lt;color=#e2e8f0&gt;.&lt;/color&gt;" />
</Translations>
```

## Good to Know

- The latest 50 signs are kept for `/signtp`, also across restarts.

## Support & Contact

Discord: `nasiva` · [Report an issue](https://github.com/NasivaTR/SignGuard/issues)

MIT licensed, provided "as is" without warranty. Default chat icons are [Twemoji](https://github.com/twitter/twemoji) graphics, CC-BY 4.0.
