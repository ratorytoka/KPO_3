const upload = document.querySelector("#upload");
const lookup = document.querySelector("#lookup");
const uploadResult = document.querySelector("#upload-result");
const summaryResult = document.querySelector("#summary-result");

async function request(path, options) {
  const response = await fetch(path, options);
  const isJson = response.headers.get("content-type")?.includes("json");
  const body = isJson ? await response.json() : {};
  if (!response.ok)
    throw new Error(body.detail || `Ошибка HTTP ${response.status}.`);
  return body;
}

function showMessage(target, text, isError = false) {
  const message = document.createElement("p");
  message.textContent = text;
  if (isError) message.className = "error";
  target.replaceChildren(message);
}

function showReport(target, report) {
  const card = document.querySelector("#report").content.cloneNode(true);
  const submission = report.submission;
  const status = card.querySelector(".status");
  status.textContent = report.success ? "Проверка пройдена" : "Проверка не пройдена";
  status.classList.add(report.success ? "success" : "failed");
  card.querySelector(".student").textContent = submission.student;
  card.querySelector(".file").textContent = `${submission.fileName} · ${submission.size} байт`;
  card.querySelector(".date").textContent = "Проверено " + new Date(report.checkedAt).toLocaleString("ru-RU");
  card.querySelector(".id").textContent = "ID сдачи " + submission.id;
  card.querySelector(".report-link").href = `/submissions/${submission.id}/report`;

  for (const detail of report.details) {
    const item = document.createElement("li");
    item.textContent = detail;
    card.querySelector("ul").append(item);
  }

  target.append(card);
}

async function submit() {
  const button = upload.querySelector("button");
  button.disabled = true;
  showMessage(uploadResult, "Идёт проверка…");
  try {
    const report = await request("/submissions", { method: "POST", body: new FormData(upload) });
    uploadResult.replaceChildren();
    showReport(uploadResult, report);
  } catch (error) {
    showMessage(uploadResult, error.message, true);
  } finally {
    button.disabled = false;
  }
}

async function loadReports(assignmentId) {
  showMessage(summaryResult, "Загружаем отчёты…");
  try {
    const summary = await request(`/assignments/${encodeURIComponent(assignmentId)}/reports`);
    if (summary.total === 0) {
      showMessage(summaryResult, "Готовых отчётов пока нет.");
      return;
    }
    showMessage(summaryResult, `Всего ${summary.total} · прошли ${summary.succeeded} · не прошли ${summary.failed}`);
    for (const report of summary.reports) showReport(summaryResult, report);
  } catch (error) {
    showMessage(summaryResult, error.message, true);
  }
}

upload.addEventListener("submit", event => {
  event.preventDefault();
  submit();
});

lookup.addEventListener("submit", event => {
  event.preventDefault();
  loadReports(lookup.elements.assignmentId.value.trim());
});
