// Voix de Sora : génère les répliques de Localization.txt avec ElevenLabs.
// node speak-lines.mjs <clé ou préfixe>… [--lang fr,en] [--voice <id>] [--out <dossier>] [--force]
// Par défaut : Assets/_Project/Audio/Voice/Resources/Voice/<langue>/<clé>.mp3 (chargé par DialogueManager).
import fs from "node:fs";
import path from "node:path";
import { Readable } from "node:stream";
import { pipeline } from "node:stream/promises";
import { fileURLToPath } from "node:url";
import { elevenlabs } from "./client.mjs";

const here = path.dirname(fileURLToPath(import.meta.url));
const root = path.resolve(here, "../..");
const cfg = JSON.parse(fs.readFileSync(path.join(here, "sora-voice.json"), "utf8"));
const args = process.argv.slice(2);
const opt = (name, def) => { const i = args.indexOf(name); return i >= 0 ? args.splice(i, 2)[1] : def; };
const force = args.includes("--force"); if (force) args.splice(args.indexOf("--force"), 1);
const langs = opt("--lang", "fr,en").split(",");
const voiceId = opt("--voice", cfg.voiceId);
const outRoot = opt("--out", path.join(root, "Assets/_Project/Audio/Voice/Resources/Voice"));
const column = { fr: 1, en: 2 };

const table = fs.readFileSync(path.join(root, "Assets/_Project/Data/Resources/Localization.txt"), "utf8")
  .split(/\r?\n/).map(l => l.split("\t")).filter(c => c.length >= 3 && !c[0].startsWith("#"));
const rows = table.filter(c => args.some(a => c[0] === a || (a.endsWith(".") && c[0].startsWith(a))));
if (!rows.length) { console.error("Aucune clé trouvée pour", args.join(" ")); process.exit(1); }

// Texte parlé : sans guillemets ni retours à la ligne
const spoken = s => s.replace(/\n/g, " ").replace(/[«»“”"]/g, "").replace(/\s+/g, " ").trim();
let chars = 0;
for (const lang of langs)
  for (const c of rows)
  {
    const file = path.join(outRoot, lang, `${c[0]}.mp3`);
    if (fs.existsSync(file) && !force) { console.log("déjà là :", path.relative(root, file)); continue; }
    const text = spoken(c[column[lang]]); chars += text.length;
    const audio = await elevenlabs.textToSpeech.convert(voiceId, {
      text, modelId: cfg.modelId, languageCode: lang, outputFormat: "mp3_44100_128",
      voiceSettings: cfg.voiceSettings, audioEffects: cfg.audioEffects,
    });
    fs.mkdirSync(path.dirname(file), { recursive: true });
    await pipeline(Readable.fromWeb(audio), fs.createWriteStream(file));
    console.log(`${lang} ${c[0]} (${text.length} car.) → ${path.relative(root, file)}`);
  }
console.log(`caractères envoyés : ${chars}`);
