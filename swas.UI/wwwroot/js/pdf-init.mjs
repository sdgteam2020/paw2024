import * as pdfjsLib from "../lib/pdfjs/build/pdf.mjs";

console.log("PDF Init file loaded successfully");

window.pdfjsLib = pdfjsLib;

pdfjsLib.GlobalWorkerOptions.workerSrc =
    new URL(
        "../lib/pdfjs/build/pdf.worker.mjs",
        import.meta.url
    ).href;

console.log("PDF.js Loaded:", window.pdfjsLib);
console.log("PDF.js Version:", pdfjsLib.version);
console.log("Worker Path:", pdfjsLib.GlobalWorkerOptions.workerSrc);