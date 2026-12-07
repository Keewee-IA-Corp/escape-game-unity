// Liste les voix prêtes à l'emploi du compte : node list-voices.mjs
import { elevenlabs } from "./client.mjs";
const r = await elevenlabs.voices.getAll();
for (const v of r.voices) if (v.category === "premade") console.log(`${v.voiceId}\t${v.name}\t${JSON.stringify(v.labels ?? {})}\t${(v.description ?? "").slice(0, 80)}`);
