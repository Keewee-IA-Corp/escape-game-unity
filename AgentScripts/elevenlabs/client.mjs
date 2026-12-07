// Client ElevenLabs pour l'outillage hors jeu (Node). Ne jamais l'utiliser dans le jeu WebGL : la clé serait publique.
// La clé ELEVENLABS_API_KEY est lue dans le fichier .env à la racine du projet (ignoré par Git).
import { fileURLToPath } from "node:url";
import path from "node:path";
import fs from "node:fs";

const envPath = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "../../.env");
if (!process.env.ELEVENLABS_API_KEY && fs.existsSync(envPath)) process.loadEnvFile(envPath);

// Import après le chargement de la clé : le SDK lit ELEVENLABS_API_KEY dans l'environnement.
const { ElevenLabsClient } = await import("@elevenlabs/elevenlabs-js");
export const elevenlabs = new ElevenLabsClient();
