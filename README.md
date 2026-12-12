# Edufern Reader (.NET)

An offline reading helper. The model runs on the computer with llama.cpp.

## Run the web version
1. Install the .NET 10 SDK.
2. Download a free model while online and put the `.gguf` file in the `models` folder:
   - `qwen2.5-1.5b-instruct-q4_k_m.gguf` (about 1 GB, Apache 2.0) from
     https://huggingface.co/Qwen/Qwen2.5-1.5B-Instruct-GGUF
   - Weak laptops: the 0.5B version from
     https://huggingface.co/Qwen/Qwen2.5-0.5B-Instruct-GGUF
   Keep one model in the folder; the app loads the first one by name. To choose another model, place it in a separate folder and point the app or evaluator at that folder.
3. In this folder:

       dotnet run --project tests/Edufern.Checks
       dotnet run --project src/Edufern.Web

4. Open http://localhost:5080 and click **Load helper**.

To select a model from another folder, pass that folder to the web app:

    dotnet run --project src/Edufern.Web -- --ModelsFolder="C:\path\to\model-folder"

The first build downloads packages and needs internet. After that, run it with
Wi-Fi off. For other laptops, publish once and copy by USB:

    dotnet publish src/Edufern.Web -c Release -r win-x64 --self-contained -o publish

Copy `publish` and your model to the laptop, putting the model in `publish/models`.
Then, from inside `publish`, run:

    Edufern.Web.exe --ModelsFolder=models

and open http://localhost:5080.

## Check a model
    dotnet run -c Release --project src/Edufern.Eval -- models

The evaluator checks the selected `.gguf` against the sample questions, prints each question's time, and reports the prompt version and pass count. To compare a second model, put its `.gguf` in a separate folder and pass that folder instead:

    dotnet run -c Release --project src/Edufern.Eval -- "C:\path\to\other-model-folder"

### Models tried

- Qwen 2.5 1.5B Instruct Q4_K_M (`qwen2.5-1.5b-instruct-q4_k_m.gguf`), local CPU.

## Windows desktop app (.NET MAUI)

    dotnet workload install maui
    dotnet run --project maui/Edufern.Maui

Put the model in `%LOCALAPPDATA%\Edufern\models`.

## Layout
- `Edufern.Core`  book splitting, search, prompt, safety rules
- `Edufern.Data`  Entity Framework Core with SQLite (added books)
- `Edufern.AI`    llama.cpp through LLamaSharp
- `Edufern.UI`    the Blazor screen shared by web and MAUI
- `Edufern.Web`   ASP.NET Core host

## Privacy
Chat is not saved. Added books are stored in a local SQLite file. No accounts or analytics.

## Not verified or not done
- Database, AI and MAUI code have not been built yet (see first build above)
- Phone and tablet builds (the web version runs on one computer, not phones)
- Languages other than English
- Specialist review of safety rules and legal review for POPIA
