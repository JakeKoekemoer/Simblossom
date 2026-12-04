// Builds the two privacy-policy pages as Content Pages API create requests (POST /api/content-pages/{site}/admin/pages).
import { writeFileSync } from 'node:fs'
import { randomUUID } from 'node:crypto'

const updated = 'Last updated: 1 December 2026'

const part = (x) => {
  if (typeof x === 'string') return { type: 'text', text: x }
  if (x.b) return { type: 'text', text: x.b, marks: [{ type: 'bold' }] }
  if (x.a) return { type: 'text', text: x.a[0], marks: [{ type: 'link', attrs: { href: x.a[1] } }] }
  throw new Error('bad part')
}
const p = (...parts) => ({ type: 'paragraph', content: parts.map(part) })
const ul = (...items) => ({
  type: 'bulletList',
  content: items.map((i) => ({ type: 'listItem', content: [p(...(Array.isArray(i) ? i : [i]))] })),
})
const doc = (...nodes) => ({ type: 'doc', content: nodes })
const section = (eyebrow, heading, ...nodes) => ({
  type: 'SectionIntro',
  props: { id: `SectionIntro-${randomUUID()}`, eyebrow, heading, body: doc(...nodes) },
})
const page = (pageKey, title, meta, blocks) => ({
  pageKey,
  title,
  meta: { title: meta.title, description: meta.description, ogImage: null, noIndex: false, language: 'en' },
  content: { content: blocks, editor: 'puck', root: { props: {} }, schemaVersion: 1 },
})

const googlePrivacy = 'https://policies.google.com/privacy'
const googleTerms = 'https://policies.google.com/terms'

// ---------------------------------------------------------------- PopBlocks
const pbContact = '/popblocks/faq'
const popBlocks = page(
  'privacy',
  'Privacy policy',
  {
    title: 'PopBlocks privacy policy',
    description: 'PopBlocks collects nothing and sends nothing anywhere. What the game keeps on your phone, and what this website does with a message you send.',
  },
  [
    section(
      'Privacy policy',
      'PopBlocks privacy policy',
      p({ b: updated }),
      p('PopBlocks is a puzzle game for Android made by Jacques Koekemoer ("we" on this page). This policy explains what the game and this website do with information about you.'),
      p({ b: 'The short version: the game collects nothing and sends nothing anywhere.' }),
    ),
    section(
      'The game',
      'The game collects nothing',
      ul(
        'PopBlocks works fully offline. The app asks for no permissions at all, not even internet access, so it cannot send anything off your phone.',
        'There are no accounts, no sign-in, no ads, no in-app purchases and no analytics, and the game contains no tracking or advertising code from anyone else.',
        'We never see your name, e-mail address, contacts, location, photos or anything else on your phone.',
      ),
    ),
    section(
      'On your phone',
      'What stays on your phone',
      ul(
        'Your progress and settings are saved on your phone, so you can carry on where you left off.',
        ['On Android 10 and newer, PopBlocks also keeps a copy of your progress in a small text file, ', { b: 'Documents/PopBlocks/popblocks-save.txt' }, ', so reinstalling the game does not lose it. No permission is needed for this and nothing is uploaded.'],
        'In Settings you can back up that file, delete it, or erase all your progress at any time. Uninstalling the game removes everything else it saved.',
        "The game switches off Android's automatic cloud backup, so your progress is not copied to your Google account either.",
        "If something goes wrong, technical notes are written to your phone's own system log. They never leave your phone.",
      ),
    ),
    section(
      'Sharing',
      'Sharing is up to you',
      p("Settings can turn your progress into a save code: one line of text you can use to move your progress to another phone. It holds game progress only. Nothing is shared unless you choose to share it through your phone's share sheet, and the app you share it with handles it under its own privacy policy."),
    ),
    section(
      'Google Play',
      'Downloading from Google Play',
      p('You get PopBlocks from Google Play. Google may collect information about your download and your device under ', { a: ["Google's Privacy Policy", googlePrivacy] }, '.'),
      p('Like every developer, we can see combined statistics in the Google Play Console, such as the number of installs and ratings and, if you allowed your phone to share usage and diagnostics with Google, anonymous crash reports from Android. They do not tell us who you are. We use them only to make the game better.'),
    ),
    section(
      'This website',
      'This website and the contact form',
      ul(
        'This website uses no cookies for tracking, analytics or advertising.',
        'Its fonts come from Google Fonts, so your browser asks Google for them and Google sees your IP address when it does.',
        'The servers that host the site may keep short technical logs, such as your IP address and the page you asked for, to keep it running and secure.',
      ),
      p('When you send a message through the ', { a: ['contact form on the FAQ page', pbContact] }, ', we receive what you type in: your name, surname, e-mail address, phone number (optional) and message. We use it only to answer you. It is stored on our server, never sold, never shared and never used for marketing. We keep a message only as long as we need it to deal with your question, and delete it sooner if you ask.'),
      p('The form is protected by Google reCAPTCHA, which sends Google information about your browser and how you use the page to check that you are not a bot. ', { a: ["Google's Privacy Policy", googlePrivacy] }, ' and ', { a: ['Terms of Service', googleTerms] }, ' apply.'),
    ),
    section(
      'Children',
      'Children',
      p('PopBlocks is rated for everyone, including young children. Because the game collects no personal information, it collects none from children either. The contact form is meant for grown-ups: if a child has sent us a message, let us know and we will delete it.'),
    ),
    section(
      'Your rights',
      'Your rights and how to reach us',
      p('The only personal information we could hold about you is a message you sent us. You can ask to see it, correct it or have it deleted, and you can complain to the data protection authority where you live.'),
      p('To ask a question about this policy or about your information, use the ', { a: ['contact form on the FAQ page', pbContact] }, '.'),
    ),
    section(
      'Changes',
      'Changes to this policy',
      p('If this policy changes, we will update this page and the date at the top. PopBlocks will never start collecting personal information without saying so here first.'),
    ),
  ],
)

// ---------------------------------------------------------------- SimBlossom
const sbContact = 'https://koekemoer.co/#contact'
const simBlossom = page(
  'privacy',
  'Privacy policy',
  {
    title: 'SimBlossom privacy policy',
    description: 'SimBlossom collects nothing and sends nothing anywhere. What the game keeps on your phone, and what you can choose to share.',
  },
  [
    section(
      'Privacy policy',
      'SimBlossom privacy policy',
      p({ b: updated }),
      p('SimBlossom is a farming game for Android made by Jacques Koekemoer ("we" on this page). This policy explains what the game and this website do with information about you.'),
      p({ b: 'The short version: the game collects nothing and sends nothing anywhere.' }),
    ),
    section(
      'The game',
      'The game collects nothing',
      ul(
        'SimBlossom works fully offline. The app asks for no permissions at all, not even internet access, so it cannot send anything off your phone.',
        'There are no accounts, no sign-in, no ads, no in-app purchases and no analytics, and the game contains no tracking or advertising code from anyone else.',
        'We never see your name, e-mail address, contacts, location, photos or anything else on your phone.',
      ),
    ),
    section(
      'On your phone',
      'What stays on your phone',
      ul(
        "Your farms and settings are saved in the game's own private storage on your phone. No other app can read them.",
        "The game switches off Android's automatic cloud backup, so your farms are not copied to your Google account.",
        'Uninstalling the game deletes your farms. If you want to keep one, make a backup first (see below).',
        "Vibration uses your screen's built-in touch feedback, which needs no permission. You can turn it off in Settings.",
      ),
    ),
    section(
      'Your choice',
      'Backups and crash reports: shared only if you choose',
      ul(
        [{ b: 'Back up a farm: ' }, "the game saves that farm (its progress and the farm name you chose) as a file and opens your phone's share sheet. You decide where it goes, for example your own cloud storage or an e-mail to yourself."],
        [{ b: 'Restore a backup: ' }, "your phone's file picker opens, and the game reads only the file you pick."],
        [{ b: 'Crash reports: ' }, 'if the game crashes, it writes a report on your phone. It holds when it happened, the game version, the Android version, your phone make and model, how much memory was in use, and technical details of the error and the last few steps in the game. It holds no farm name or save data.'],
        [{ b: 'Nothing is sent anywhere. ' }, 'You can read, share or delete crash reports in Settings, under Game, Crash reports. If you choose to share one with us, we use it only to fix the problem.'],
      ),
      p('Whatever you share goes through the app you pick, which handles it under its own privacy policy.'),
    ),
    section(
      'Google Play',
      'Downloading from Google Play',
      p('You get SimBlossom from Google Play. Google may collect information about your download and your device under ', { a: ["Google's Privacy Policy", googlePrivacy] }, '.'),
      p('Like every developer, we can see combined statistics in the Google Play Console, such as the number of installs and ratings and, if you allowed your phone to share usage and diagnostics with Google, anonymous crash reports from Android. They do not tell us who you are. We use them only to make the game better.'),
    ),
    section(
      'This website',
      'This website',
      ul(
        'This website uses no cookies for tracking, analytics or advertising.',
        'Its fonts come from Google Fonts, so your browser asks Google for them and Google sees your IP address when it does.',
        'The servers that host the site may keep short technical logs, such as your IP address and the page you asked for, to keep it running and secure.',
      ),
      p('When you send a message through the ', { a: ['contact form on koekemoer.co', sbContact] }, ', we receive what you type in, such as your name, e-mail address and message. We use it only to answer you. It is stored on our server, never sold, never shared and never used for marketing. We keep a message only as long as we need it to deal with your question, and delete it sooner if you ask. The form is protected by Google reCAPTCHA, which sends Google information about your browser and how you use the page to check that you are not a bot; ', { a: ["Google's Privacy Policy", googlePrivacy] }, ' and ', { a: ['Terms of Service', googleTerms] }, ' apply.'),
    ),
    section(
      'Children',
      'Children',
      p('SimBlossom is suitable for all ages. Because the game collects no personal information, it collects none from children either. The contact form is meant for grown-ups: if a child has sent us a message, let us know and we will delete it.'),
    ),
    section(
      'Your rights',
      'Your rights and how to reach us',
      p('The only personal information we could hold about you is a message you sent us, or a backup or crash report you chose to share with us. You can ask to see it, correct it or have it deleted, and you can complain to the data protection authority where you live.'),
      p('To ask a question about this policy or about your information, use the ', { a: ['contact form on koekemoer.co', sbContact] }, '.'),
    ),
    section(
      'Changes',
      'Changes to this policy',
      p('If this policy changes, we will update this page and the date at the top. SimBlossom will never start collecting personal information without saying so here first.'),
    ),
  ],
)

const dir = process.argv[2] ?? '.'
writeFileSync(`${dir}/popblocks-privacy.json`, JSON.stringify(popBlocks))
writeFileSync(`${dir}/simblossom-privacy.json`, JSON.stringify(simBlossom, null, 2))
console.log('ok', JSON.stringify(popBlocks).length, JSON.stringify(simBlossom).length)
