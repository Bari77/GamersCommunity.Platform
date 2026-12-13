(globalThis as { ngDevMode?: boolean }).ngDevMode ??= true;

import { initFederation } from "@angular-architects/native-federation-v4";

// Games are not listed here: each remote is connected from its route, built from the Platform's answer.
initFederation({})
    .then(() => import("./bootstrap"))
    .catch((err) => console.error(err));
