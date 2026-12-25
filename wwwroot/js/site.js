(() => {
  "use strict";

  const STORAGE_KEY = "humg-language-cdr-v1";
  const today = new Date();
  const isoDate = (offsetDays = 0) => {
    const date = new Date(today);
    date.setDate(date.getDate() + offsetDays);
    return date.toISOString().slice(0, 10);
  };
  const seed = {
    students: [
      { id: "2121050001", name: "Nguyễn Minh Anh", cohort: "K67", faculty: "Công nghệ thông tin", major: "Công nghệ thông tin", className: "DCCTCT67_01", year: 3 },
      { id: "2121050002", name: "Trần Hoàng Nam", cohort: "K67", faculty: "Kinh tế", major: "Kinh tế", className: "DCCTKT67_02", year: 3 },
      { id: "2121050003", name: "Lê Thu Hà", cohort: "K66", faculty: "Công nghệ thông tin", major: "Công nghệ thông tin", className: "DCCTCT66_03", year: 4 },
      { id: "2121050004", name: "Phạm Quốc Bảo", cohort: "K65", faculty: "Kỹ thuật mỏ", major: "Kỹ thuật mỏ", className: "DCCTKT65_01", year: 5 },
      { id: "2121050005", name: "Vũ Ngọc Linh", cohort: "K66", faculty: "Kinh tế", major: "Kinh tế", className: "DCCTKT66_01", year: 4 },
      { id: "2121050006", name: "Đỗ Đức Huy", cohort: "K67", faculty: "Kỹ thuật mỏ", major: "Kỹ thuật mỏ", className: "DCCTKT67_02", year: 3 },
      { id: "2121050007", name: "Hoàng Yến Nhi", cohort: "K65", faculty: "Công nghệ thông tin", major: "Công nghệ thông tin", className: "DCCTCT65_02", year: 5 },
      { id: "2121050008", name: "Bùi Thành Đạt", cohort: "K66", faculty: "Trắc địa - Bản đồ", major: "Trắc địa - Bản đồ", className: "DCCTTD66_01", year: 4 },
      { id: "2121050009", name: "Đặng Phương Thảo", cohort: "K67", faculty: "Kinh tế", major: "Kinh tế", className: "DCCTKT67_03", year: 3 },
      { id: "2121050010", name: "Ngô Anh Tuấn", cohort: "K65", faculty: "Kỹ thuật mỏ", major: "Kỹ thuật mỏ", className: "DCCTKT65_03", year: 5 },
      { id: "2121050011", name: "Dương Khánh Vy", cohort: "K66", faculty: "Công nghệ thông tin", major: "Công nghệ thông tin", className: "DCCTCT66_02", year: 4 },
      { id: "2121050012", name: "Phan Gia Hưng", cohort: "K67", faculty: "Trắc địa - Bản đồ", major: "Trắc địa - Bản đồ", className: "DCCTTD67_01", year: 3 },
      { id: "2121050013", name: "Mai Thanh Tùng", cohort: "K65", faculty: "Kinh tế", major: "Kinh tế", className: "DCCTKT65_04", year: 5 },
      { id: "2121050014", name: "Lý Hải Yến", cohort: "K66", faculty: "Kỹ thuật mỏ", major: "Kỹ thuật mỏ", className: "DCCTKT66_04", year: 4 },
      { id: "2121050015", name: "Cao Minh Đức", cohort: "K67", faculty: "Công nghệ thông tin", major: "Công nghệ thông tin", className: "DCCTCT67_04", year: 3 }
    ],
    records: [
      { id: "HS-2025-0142", studentId: "2121050001", type: "TOEIC", number: "24VN001234AB", score: 650, listening: 340, speaking: null, reading: 310, writing: null, examDate: "2025-09-10", expiry: "2027-09-10", issuer: "IIG Việt Nam", submittedAt: isoDate(-1), status: "pending", fileName: "toeic_certificate_anh.pdf" },
      { id: "HS-2025-0141", studentId: "2121050003", type: "IELTS", number: "24VN009876CD", score: 6.5, listening: 6.5, speaking: 6, reading: 7, writing: 6, examDate: "2025-08-21", expiry: "2027-08-21", issuer: "IDP Education", submittedAt: isoDate(-1), status: "pending", fileName: "ielts_tran_thu_ha.jpg" },
      { id: "HS-2025-0140", studentId: "2121050008", type: "VSTEP", number: "VSTEP-2025-3301", score: 5.5, listening: 5, speaking: 5.5, reading: 6, writing: 5.5, examDate: "2025-08-03", expiry: "2027-08-03", issuer: "Đại học Quốc gia Hà Nội", submittedAt: isoDate(-2), status: "original", fileName: "vstep_thanh_dat.png" },
      { id: "HS-2025-0139", studentId: "2121050002", type: "TOEIC", number: "24VN008721EF", score: 720, listening: 375, speaking: null, reading: 345, writing: null, examDate: "2025-07-12", expiry: "2027-07-12", issuer: "IIG Việt Nam", submittedAt: isoDate(-3), status: "passed", fileName: "toeic_hoang_nam.jpg" },
      { id: "HS-2025-0138", studentId: "2121050004", type: "TOEIC", number: "23VN004515GH", score: 430, listening: 225, speaking: null, reading: 205, writing: null, examDate: "2025-06-11", expiry: "2027-06-11", issuer: "IIG Việt Nam", submittedAt: isoDate(-4), status: "rejected", reason: "Chứng chỉ không đủ mức điểm chuẩn đầu ra (yêu cầu tối thiểu 500 điểm).", fileName: "toeic_quoc_bao.jpg" },
      { id: "HS-2025-0137", studentId: "2121050005", type: "IELTS", number: "IELTS-88112025", score: 6, listening: 6, speaking: 5.5, reading: 6, writing: 6, examDate: "2025-05-14", expiry: "2027-05-14", issuer: "British Council", submittedAt: isoDate(-6), status: "passed", fileName: "ielts_ngoc_linh.pdf" },
      { id: "HS-2025-0136", studentId: "2121050006", type: "VSTEP", number: "VSTEP-2025-2208", score: 3, listening: 3, speaking: 3, reading: 3, writing: 3, examDate: "2025-04-04", expiry: "2027-04-04", issuer: "Đại học Thái Nguyên", submittedAt: isoDate(-8), status: "pending", fileName: "vstep_duc_huy.jpg" },
      { id: "HS-2025-0135", studentId: "2121050007", type: "TOEIC", number: "22VN003922JK", score: 810, listening: 420, speaking: null, reading: 390, writing: null, examDate: "2025-03-19", expiry: "2027-03-19", issuer: "IIG Việt Nam", submittedAt: isoDate(-9), status: "passed", fileName: "toeic_yen_nhi.pdf" },
      { id: "HS-2025-0134", studentId: "2121050009", type: "IELTS", number: "IELTS-72112024", score: 5.5, listening: 5.5, speaking: 5, reading: 6, writing: 5, examDate: "2024-12-01", expiry: "2026-12-01", issuer: "British Council", submittedAt: isoDate(-11), status: "pending", fileName: "ielts_phuong_thao.png" },
      { id: "HS-2025-0133", studentId: "2121050010", type: "TOEIC", number: "21VN002187LM", score: 600, listening: 315, speaking: null, reading: 285, writing: null, examDate: "2024-10-10", expiry: "2026-10-10", issuer: "IIG Việt Nam", submittedAt: isoDate(-14), status: "passed", fileName: "toeic_anh_tuan.pdf" },
      { id: "HS-2025-0132", studentId: "2121050011", type: "VSTEP", number: "VSTEP-2024-1903", score: 4.5, listening: 4.5, speaking: 4, reading: 5, writing: 4, examDate: "2024-09-08", expiry: "2026-09-08", issuer: "Đại học Sư phạm Hà Nội", submittedAt: isoDate(-16), status: "rejected", reason: "Thông tin ngày thi khai báo chưa trùng khớp với chứng chỉ gốc.", fileName: "vstep_khanh_vy.jpg" },
      { id: "HS-2025-0131", studentId: "2121050013", type: "IELTS", number: "IELTS-09222024", score: 6, listening: 6.5, speaking: 5.5, reading: 6, writing: 6, examDate: "2024-06-18", expiry: "2026-06-18", issuer: "IDP Education", submittedAt: isoDate(-18), status: "pending", fileName: "ielts_thanh_tung.pdf" }
    ],
    policies: [
      { id: "P-K65-CT", cohort: "K65", major: "Công nghệ thông tin", type: "TOEIC", score: 500, subscore: 0, validity: 24 },
      { id: "P-K65-IELTS", cohort: "K65", major: "Công nghệ thông tin", type: "IELTS", score: 5, subscore: 0, validity: 24 },
      { id: "P-K66-VSTEP", cohort: "K66", major: "Kinh tế", type: "VSTEP", score: 4, subscore: 0, validity: 24 },
      { id: "P-K67-TOEIC", cohort: "K67", major: "Công nghệ thông tin", type: "TOEIC", score: 500, subscore: 0, validity: 24 },
      { id: "P-K67-IELTS", cohort: "K67", major: "Kinh tế", type: "IELTS", score: 5, subscore: 0, validity: 24 },
      { id: "P-ALL-VSTEP", cohort: "K65–K67", major: "Các ngành", type: "VSTEP", score: 4, subscore: 0, validity: 24 }
    ]
  };

  const $ = (selector, root = document) => root.querySelector(selector);
  const $$ = (selector, root = document) => Array.from(root.querySelectorAll(selector));
  const escapeHtml = (value) => String(value ?? "").replace(/[&<>"']/g, (char) => ({
    "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;"
  }[char]));
  const formatDate = (value) => {
    if (!value) return "—";
    const date = new Date(`${value}T00:00:00`);
    return Number.isNaN(date.getTime()) ? "—" : new Intl.DateTimeFormat("vi-VN").format(date);
  };
  const numberFormat = (value) => new Intl.NumberFormat("vi-VN").format(value);
  const statusText = { pending: "Chờ duyệt", passed: "Đã đạt CĐR", rejected: "Từ chối / Chưa đạt", original: "Cần hậu kiểm bản gốc" };
  const statusClass = { pending: "status-pending", passed: "status-passed", rejected: "status-rejected", original: "status-original" };
  const certificateColors = { TOEIC: "#2c63a9", IELTS: "#60a5a0", VSTEP: "#eeb65b", Khác: "#98a8bd" };
  let state;
  let currentRecordId = null;
  let currentRole = "staff";
  let currentStudentId = "";
  let zoom = 100;
  let rotation = 0;
  let editingPolicyId = null;
  let selectedUpload = null;
  let selectedPreviewUrl = null;

  function showToast(message, isError = false) {
    const toast = document.createElement("div");
    toast.className = `toast${isError ? " error" : ""}`;
    toast.textContent = message;
    $("#toastContainer").append(toast);
    window.setTimeout(() => toast.remove(), 3500);
  }

  function loadState() {
    const saved = localStorage.getItem(STORAGE_KEY);
    if (!saved) return structuredClone(seed);
    try {
      const parsed = JSON.parse(saved);
      if (!Array.isArray(parsed.students) || !Array.isArray(parsed.records) || !Array.isArray(parsed.policies)) {
        throw new Error("Dữ liệu lưu không đúng định dạng.");
      }
      return parsed;
    } catch (error) {
      console.error("Không thể đọc dữ liệu demo đã lưu:", error);
      showToast("Dữ liệu lưu bị lỗi định dạng. Hãy tải lại trang hoặc xóa dữ liệu demo.", true);
      return structuredClone(seed);
    }
  }

  function saveState() {
    try {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(state));
      return true;
    } catch (error) {
      console.error("Không thể lưu dữ liệu demo:", error);
      showToast("Không thể lưu vào trình duyệt. Hãy kiểm tra dung lượng lưu trữ.", true);
      return false;
    }
  }

  function getStudent(id) {
    return state.students.find((student) => student.id === id);
  }

  function getStudentRecords(id) {
    return state.records.filter((record) => record.studentId === id);
  }

  function studentHasPassed(id) {
    return getStudentRecords(id).some((record) => record.status === "passed");
  }

  function getRule(student, type) {
    const matching = state.policies.filter((policy) => policy.type === type);
    return matching.find((policy) => policy.cohort === student.cohort && policy.major === student.major)
      || matching.find((policy) => (policy.cohort === student.cohort || policy.cohort === "K65–K67") && policy.major === "Các ngành")
      || matching.find((policy) => policy.cohort === "K65–K67" && policy.major === student.major)
      || matching.find((policy) => policy.cohort === "K65–K67" && policy.major === "Các ngành")
      || matching[0]
      || { score: type === "TOEIC" ? 500 : type === "IELTS" ? 5 : 4, subscore: 0, validity: 24 };
  }

  function badge(status) {
    return `<span class="status-badge ${statusClass[status] || "status-pending"}">${escapeHtml(statusText[status] || statusText.pending)}</span>`;
  }

  function initials(name) {
    return String(name || "").split(/\s+/).filter(Boolean).slice(-2).map((part) => part[0]).join("").toUpperCase();
  }

  function studentCell(student) {
    if (!student) return `<div class="student-cell"><span class="mini-avatar">?</span><span><strong>Không xác định</strong></span></div>`;
    return `<div class="student-cell"><span class="mini-avatar">${escapeHtml(initials(student.name))}</span><span><strong>${escapeHtml(student.name)}</strong><small>${escapeHtml(student.id)} · ${escapeHtml(student.className)}</small></span></div>`;
  }

  function points(record) {
    return `${escapeHtml(record.score)}<small>${record.listening == null ? "" : `N ${escapeHtml(record.listening)} · `}${record.speaking == null ? "" : `Nói ${escapeHtml(record.speaking)} · `}${record.reading == null ? "" : `Đ ${escapeHtml(record.reading)} · `}${record.writing == null ? "" : `V ${escapeHtml(record.writing)}`}</small>`;
  }

  function initFilters() {
    const faculties = [...new Set(state.students.map((student) => student.faculty))].sort();
    const cohorts = [...new Set(state.students.map((student) => student.cohort))].sort();
    ["facultyFilter", "studentFacultyFilter"].forEach((id) => {
      const select = $(`#${id}`);
      select.innerHTML = `<option value="">Tất cả khoa</option>${faculties.map((faculty) => `<option>${escapeHtml(faculty)}</option>`).join("")}`;
    });
    ["cohortFilter", "studentCohortFilter"].forEach((id) => {
      const select = $(`#${id}`);
      select.innerHTML = `<option value="">Tất cả khóa</option>${cohorts.map((cohort) => `<option>${escapeHtml(cohort)}</option>`).join("")}`;
    });
    $("#studentAccount").innerHTML = state.students.map((student) => `<option value="${escapeHtml(student.id)}">${escapeHtml(student.id)} · ${escapeHtml(student.name)}</option>`).join("");
    if (!currentStudentId || !getStudent(currentStudentId)) currentStudentId = state.students[0]?.id || "";
    $("#studentAccount").value = currentStudentId;
  }

  function renderDashboard() {
    const passedIds = new Set(state.students.filter((student) => studentHasPassed(student.id)).map((student) => student.id));
    const pending = state.records.filter((record) => record.status === "pending");
    const finalUnpassed = state.students.filter((student) => student.year >= 4 && !passedIds.has(student.id));
    $("#kpiTotal").textContent = numberFormat(state.students.length);
    $("#kpiPass").textContent = `${state.students.length ? Math.round((passedIds.size / state.students.length) * 100) : 0}%`;
    $("#kpiPending").textContent = numberFormat(pending.length);
    $("#kpiFinalYear").textContent = numberFormat(finalUnpassed.length);
    $("#passProgress").style.width = `${state.students.length ? Math.round((passedIds.size / state.students.length) * 100) : 0}%`;
    $("#pendingNavCount").textContent = pending.length;

    const faculties = [...new Set(state.students.map((student) => student.faculty))];
    $("#facultyChart").innerHTML = faculties.map((faculty) => {
      const students = state.students.filter((student) => student.faculty === faculty);
      const count = students.filter((student) => passedIds.has(student.id)).length;
      const percent = students.length ? Math.round(count / students.length * 100) : 0;
      return `<div class="bar-group" title="${escapeHtml(faculty)}: ${percent}% đạt"><div class="bar-pair"><i class="bar" style="height:${percent}%"></i><i class="bar missed" style="height:${100 - percent}%"></i></div><span class="bar-label">${escapeHtml(faculty.replace("Công nghệ ", "CN ").replace("Kỹ thuật ", "KT ").replace("Trắc địa - ", ""))}</span></div>`;
    }).join("");

    const counts = { TOEIC: 0, IELTS: 0, VSTEP: 0 };
    state.records.forEach((record) => { counts[record.type] = (counts[record.type] || 0) + 1; });
    const total = state.records.length;
    let start = 0;
    const segments = Object.entries(counts).filter(([, count]) => count > 0).map(([type, count]) => {
      const from = start;
      start += total ? count / total * 360 : 0;
      return `${certificateColors[type]} ${from}deg ${start}deg`;
    });
    $("#certificateDonut").style.background = segments.length ? `conic-gradient(${segments.join(",")})` : "#e8edf2";
    $("#certificateTotal").textContent = numberFormat(total);
    $("#certificateLegend").innerHTML = Object.entries(counts).map(([type, count]) => `<span><i style="background:${certificateColors[type]}"></i>${type}<b>${total ? Math.round(count / total * 100) : 0}%</b></span>`).join("");

    const latest = [...state.records].sort((a, b) => b.submittedAt.localeCompare(a.submittedAt)).slice(0, 5);
    $("#recentRecords").innerHTML = latest.map((record) => {
      const student = getStudent(record.studentId);
      return `<tr><td>${studentCell(student)}</td><td><span class="cert-chip">${escapeHtml(record.type)}</span></td><td>${formatDate(record.submittedAt)}</td><td>${badge(record.status)}</td><td><button class="action-button" data-process="${escapeHtml(record.id)}">${record.status === "pending" || record.status === "original" ? "Xử lý" : "Chi tiết"}</button></td></tr>`;
    }).join("");
    $("#recentEmpty").classList.toggle("hidden", latest.length > 0);
  }

  function getFilteredRecords() {
    const search = $("#recordSearch").value.trim().toLocaleLowerCase("vi");
    const faculty = $("#facultyFilter").value;
    const cohort = $("#cohortFilter").value;
    const type = $("#typeFilter").value;
    const status = $("#statusFilter").value;
    return [...state.records].filter((record) => {
      const student = getStudent(record.studentId) || {};
      const text = `${student.id || ""} ${student.name || ""} ${student.className || ""} ${record.number || ""} ${record.id || ""}`.toLocaleLowerCase("vi");
      return (!search || text.includes(search)) && (!faculty || student.faculty === faculty) && (!cohort || student.cohort === cohort) && (!type || record.type === type) && (!status || record.status === status);
    }).sort((a, b) => b.submittedAt.localeCompare(a.submittedAt));
  }

  function renderRecords() {
    const records = getFilteredRecords();
    $("#recordCount").textContent = `${records.length} hồ sơ`;
    $("#recordsTable").innerHTML = records.map((record) => {
      const student = getStudent(record.studentId);
      const expired = record.expiry < isoDate();
      return `<tr><td><strong>${escapeHtml(record.id)}</strong></td><td>${studentCell(student)}</td><td><span class="cert-chip">${escapeHtml(record.type)}</span></td><td><div class="score-cell">${escapeHtml(record.number)}${points(record)}</div></td><td class="${expired ? "expired" : ""}">${formatDate(record.expiry)}${expired ? " · Hết hạn" : ""}</td><td>${badge(record.status)}</td><td><button class="action-button" data-process="${escapeHtml(record.id)}">${record.status === "pending" || record.status === "original" ? "Xử lý" : "Chi tiết"}</button></td></tr>`;
    }).join("");
    $("#recordsEmpty").classList.toggle("hidden", records.length > 0);
  }

  function renderStudents() {
    const search = $("#studentSearch").value.trim().toLocaleLowerCase("vi");
    const faculty = $("#studentFacultyFilter").value;
    const cohort = $("#studentCohortFilter").value;
    const progress = $("#studentStatusFilter").value;
    const passed = state.students.filter((student) => studentHasPassed(student.id));
    $("#studentTotal").textContent = numberFormat(state.students.length);
    $("#studentPassed").textContent = numberFormat(passed.length);
    $("#studentUnpassed").textContent = numberFormat(state.students.length - passed.length);
    $("#studentFinal").textContent = numberFormat(state.students.filter((student) => student.year >= 4 && !studentHasPassed(student.id)).length);
    const students = state.students.filter((student) => {
      const text = `${student.id} ${student.name} ${student.className} ${student.major}`.toLocaleLowerCase("vi");
      const hasPassed = studentHasPassed(student.id);
      return (!search || text.includes(search)) && (!faculty || faculty === student.faculty) && (!cohort || cohort === student.cohort) && (!progress || (progress === "passed" ? hasPassed : !hasPassed));
    });
    $("#studentCount").textContent = `${students.length} sinh viên`;
    $("#studentsTable").innerHTML = students.map((student) => {
      const studentRecords = getStudentRecords(student.id);
      const rule = getRule(student, "TOEIC");
      return `<tr><td>${studentCell(student)}</td><td>${escapeHtml(student.className)}<small class="table-subline">${escapeHtml(student.faculty)}</small></td><td>${escapeHtml(student.cohort)}</td><td>${escapeHtml(student.major)}</td><td>TOEIC ${escapeHtml(rule.score)}+</td><td>${studentRecords.length} hồ sơ</td><td>${studentHasPassed(student.id) ? badge("passed") : badge(studentRecords.some((record) => record.status === "pending") ? "pending" : "rejected")}</td></tr>`;
    }).join("");
    $("#studentsEmpty").classList.toggle("hidden", students.length > 0);
  }

  function renderPolicies() {
    $("#policiesTable").innerHTML = state.policies.map((policy) => `<tr><td><strong>${escapeHtml(policy.cohort)}</strong></td><td>${escapeHtml(policy.major)}</td><td><span class="cert-chip">${escapeHtml(policy.type)}</span></td><td><strong>${escapeHtml(policy.score)}</strong></td><td>${policy.subscore ? `${escapeHtml(policy.subscore)} điểm` : "Không yêu cầu"}</td><td>${escapeHtml(policy.validity)} tháng</td><td><div class="policy-actions"><button class="action-button" data-edit-policy="${escapeHtml(policy.id)}">Sửa</button><button class="action-icon" data-delete-policy="${escapeHtml(policy.id)}" aria-label="Xóa mức chuẩn">×</button></div></td></tr>`).join("");
  }

  function renderStudentPortal() {
    const student = getStudent(currentStudentId);
    if (!student) return;
    const records = getStudentRecords(student.id).sort((a, b) => b.submittedAt.localeCompare(a.submittedAt));
    const passed = records.some((record) => record.status === "passed");
    const activeRecord = records[0];
    $("#studentInitials").textContent = initials(student.name);
    $("#studentName").textContent = student.name;
    $("#studentIdentity").textContent = `MSSV: ${student.id}`;
    $("#studentClass").textContent = student.className;
    $("#studentMajor").textContent = student.major;
    $("#studentCohort").textContent = `Khóa ${student.cohort}`;
    const rule = getRule(student, "TOEIC");
    $("#studentRequirement").textContent = `TOEIC ${rule.score}+ / IELTS 5.0+ / VSTEP B1`;
    $("#studentRequirementNote").textContent = `Hiệu lực tối thiểu ${rule.validity} tháng · Theo ngành ${student.major}`;
    $("#progressIcon").textContent = passed ? "✓" : activeRecord?.status === "pending" || activeRecord?.status === "original" ? "◷" : "!";
    $("#progressIcon").classList.toggle("done", passed);
    $("#progressTitle").textContent = passed ? "Bạn đã hoàn thành chuẩn đầu ra" : activeRecord?.status === "pending" ? "Hồ sơ đang được xét duyệt" : activeRecord?.status === "original" ? "Cần đối chiếu bản gốc" : "Bạn chưa đạt chuẩn đầu ra";
    $("#progressMessage").textContent = passed ? "Chứng chỉ của bạn đã được Phòng Đào tạo công nhận." : activeRecord?.status === "rejected" ? (activeRecord.reason || "Vui lòng kiểm tra phản hồi và nộp lại hồ sơ.") : "Nộp chứng chỉ hợp lệ để hoàn thành chuẩn đầu ra.";
    $("#stepReview").classList.toggle("current", !passed && !!activeRecord && (activeRecord.status === "pending" || activeRecord.status === "original"));
    $("#stepReview").classList.toggle("completed", passed);
    $("#stepDone").classList.toggle("done", passed);
    $("#stepDone i").textContent = passed ? "✓" : "3";
    $("#historyCount").textContent = `${records.length} hồ sơ`;
    $("#studentHistory").innerHTML = records.map((record) => `<tr><td><strong>${escapeHtml(record.id)}</strong></td><td><span class="cert-chip">${escapeHtml(record.type)}</span></td><td>${escapeHtml(record.number)}</td><td>${formatDate(record.submittedAt)}</td><td>${badge(record.status)}</td><td><div class="history-reason">${escapeHtml(record.reason || (record.status === "passed" ? "Đã đối chiếu, chứng chỉ hợp lệ." : record.status === "original" ? "Vui lòng xuất trình bản gốc tại Phòng Đào tạo." : record.status === "pending" ? "Hồ sơ đang chờ chuyên viên xử lý." : "—"))}</div></td></tr>`).join("");
    $("#historyEmpty").classList.toggle("hidden", records.length > 0);
  }

  function renderAll() {
    renderDashboard();
    renderRecords();
    renderStudents();
    renderPolicies();
    renderStudentPortal();
  }

  function openPage(page) {
    if (page === "student") {
      switchRole("student");
      return;
    }
    if (currentRole === "student") switchRole("staff");
    $$(".page-view").forEach((view) => view.classList.toggle("active", view.dataset.view === page));
    $$(".nav-link").forEach((link) => link.classList.toggle("active", link.dataset.page === page));
    $("#sidebar").classList.remove("open");
    window.scrollTo({ top: 0, behavior: "smooth" });
  }

  function switchRole(role) {
    currentRole = role;
    $$(".role-option").forEach((button) => button.classList.toggle("selected", button.dataset.role === role));
    $("#staffView").classList.toggle("hidden", role === "student");
    $("#studentView").classList.toggle("hidden", role !== "student");
    $("#userDisplayName").textContent = role === "student" ? getStudent(currentStudentId)?.name || "Sinh viên" : "Nguyễn Thu Hà";
    $("#userDisplayRole").textContent = role === "student" ? "Sinh viên" : "Chuyên viên đào tạo";
    $(".avatar").textContent = role === "student" ? initials(getStudent(currentStudentId)?.name || "SV") : "NT";
    if (role === "student") renderStudentPortal();
    window.scrollTo({ top: 0, behavior: "smooth" });
  }

  function setModalVisible(id, visible) {
    $(`#${id}`).classList.toggle("hidden", !visible);
    document.body.style.overflow = visible ? "hidden" : "";
  }

  function openVerification(recordId) {
    const record = state.records.find((item) => item.id === recordId);
    if (!record) return;
    currentRecordId = recordId;
    zoom = 100;
    rotation = 0;
    const student = getStudent(record.studentId);
    const rule = getRule(student || {}, record.type);
    const expired = record.expiry < isoDate();
    const duplicate = state.records.some((other) => other.id !== record.id && other.number.toLowerCase() === record.number.toLowerCase());
    const met = Number(record.score) >= Number(rule.score) && !expired;
    $("#modalTitle").textContent = `${record.id} · ${record.type}`;
    $("#verificationStudent").innerHTML = studentCell(student);
    $("#matchCard").classList.toggle("fail", !met);
    $("#matchCard").innerHTML = `<strong>${met ? "✓ Đạt mức chuẩn yêu cầu" : "! Chưa đạt mức chuẩn yêu cầu"}</strong>Yêu cầu ${escapeHtml(record.type)} ${escapeHtml(rule.score)} · Sinh viên đạt ${escapeHtml(record.score)}${expired ? " · Chứng chỉ đã hết hạn" : ""}`;
    $("#duplicateAlert").classList.toggle("hidden", !duplicate);
    $("#declarationDetails").innerHTML = `<div><span>Số hiệu chứng chỉ</span><strong>${escapeHtml(record.number)}</strong></div><div><span>Nơi cấp</span><strong>${escapeHtml(record.issuer)}</strong></div><div><span>Ngày thi</span><strong>${formatDate(record.examDate)}</strong></div><div><span>Ngày hết hạn</span><strong class="${expired ? "expired" : ""}">${formatDate(record.expiry)}</strong></div><div><span>Điểm tổng · ${escapeHtml(record.type)}</span><strong>${escapeHtml(record.score)}</strong></div><div><span>Điểm thành phần</span><strong>${record.listening == null ? "—" : `Nghe ${escapeHtml(record.listening)}`} ${record.speaking == null ? "" : `· Nói ${escapeHtml(record.speaking)}`} ${record.reading == null ? "" : `· Đọc ${escapeHtml(record.reading)}`} ${record.writing == null ? "" : `· Viết ${escapeHtml(record.writing)}`}</strong></div><div><span>Tệp minh chứng</span><strong>${escapeHtml(record.fileName || "Chưa đính kèm")}</strong></div><div><span>Ngày tiếp nhận</span><strong>${formatDate(record.submittedAt)}</strong></div>`;
    $("#previewName").textContent = (student?.name || "STUDENT NAME").toLocaleUpperCase("vi");
    $("#previewScore").textContent = record.score;
    $("#previewNumber").textContent = `Certificate No. ${record.number}`;
    const verificationUrls = { TOEIC: "https://www.iigvietnam.com/", IELTS: "https://ielts.idp.com/vietnam/results", VSTEP: "https://vstep.vnu.edu.vn/" };
    $("#issuerLink").href = verificationUrls[record.type] || "https://www.google.com/search?q=tra+c%E1%BB%A9u+ch%E1%BB%A9ng+ch%E1%BB%89";
    $("#rejectReasonWrap").classList.add("hidden");
    $("#rejectReason").value = "";
    $("#customRejectReason").value = "";
    $("#customRejectReason").classList.add("hidden");
    $("#approveRecord").disabled = duplicate || !met;
    $("#approveRecord").title = duplicate ? "Số hiệu bị trùng, không thể phê duyệt" : !met ? "Chứng chỉ chưa đáp ứng mức chuẩn hoặc đã hết hạn" : "";
    $("#certificateMock").style.transform = "scale(1)";
    $("#zoomLabel").textContent = "100%";
    setModalVisible("verificationModal", true);
  }

  function updateRecordStatus(status, reason = "") {
    const record = state.records.find((item) => item.id === currentRecordId);
    if (!record) return;
    const previousStatus = record.status;
    const previousReason = record.reason;
    record.status = status;
    record.reason = reason;
    if (!saveState()) {
      record.status = previousStatus;
      record.reason = previousReason;
      return;
    }
    setModalVisible("verificationModal", false);
    renderAll();
    const messages = { passed: "Đã phê duyệt chứng chỉ và công nhận chuẩn đầu ra.", original: "Đã chuyển hồ sơ sang trạng thái hậu kiểm bản gốc.", rejected: "Đã từ chối hồ sơ và gửi phản hồi cho sinh viên." };
    showToast(messages[status]);
  }

  function openPolicyModal(policy = null) {
    editingPolicyId = policy?.id || null;
    $("#policyModalTitle").textContent = policy ? "Cập nhật mức chuẩn" : "Thêm mức chuẩn";
    $("#policyCohort").value = policy?.cohort || "K65";
    $("#policyMajor").value = policy?.major || "Công nghệ thông tin";
    $("#policyType").value = policy?.type || "TOEIC";
    $("#policyScore").value = policy?.score ?? 500;
    $("#policySubscore").value = policy?.subscore || "";
    $("#policyValidity").value = policy?.validity ?? 24;
    setModalVisible("policyModal", true);
  }

  function csvCell(value) {
    let text = String(value ?? "");
    if (/^[=+\-@]/.test(text)) text = `'${text}`;
    return `"${text.replace(/"/g, '""')}"`;
  }

  function downloadCsv(filename, rows) {
    const csv = `\uFEFF${rows.map((row) => row.map(csvCell).join(",")).join("\r\n")}`;
    const url = URL.createObjectURL(new Blob([csv], { type: "text/csv;charset=utf-8" }));
    const link = document.createElement("a");
    link.href = url;
    link.download = filename;
    link.click();
    URL.revokeObjectURL(url);
    showToast("Đã xuất tệp CSV thành công.");
  }

  function updateScoreHint() {
    const type = $("#submitType").value;
    if (!type) {
      $("#scoreHint").textContent = "Chọn chứng chỉ để xem mức chuẩn";
      return;
    }
    const rule = getRule(getStudent(currentStudentId), type);
    $("#scoreHint").textContent = `Mức chuẩn tham chiếu: ${type} ${rule.score}+`;
  }

  function calculateTotalFromComponents() {
    const type = $("#submitType").value;
    const ids = type === "TOEIC" ? ["scoreListening", "scoreReading"] : ["scoreListening", "scoreSpeaking", "scoreReading", "scoreWriting"];
    const scores = ids.map((id) => $(`#${id}`).value).filter((value) => value !== "").map(Number);
    if (scores.length !== ids.length) return;
    const total = type === "TOEIC" ? scores.reduce((sum, score) => sum + score, 0) : scores.reduce((sum, score) => sum + score, 0) / scores.length;
    $("#submitScore").value = Number.isInteger(total) ? total : total.toFixed(1);
  }

  function clearUploadPreview() {
    if (selectedPreviewUrl) URL.revokeObjectURL(selectedPreviewUrl);
    selectedPreviewUrl = null;
    selectedUpload = null;
    $("#filePreview").replaceChildren();
    $("#filePreview").classList.add("hidden");
  }

  function showUpload(file) {
    if (!file) return;
    if (file.size > 10 * 1024 * 1024) {
      showToast("Tệp vượt quá dung lượng tối đa 10MB.", true);
      $("#certificateFile").value = "";
      clearUploadPreview();
      return;
    }
    if (!(file.type.startsWith("image/") || file.type === "application/pdf")) {
      showToast("Chỉ chấp nhận ảnh hoặc tệp PDF.", true);
      $("#certificateFile").value = "";
      clearUploadPreview();
      return;
    }
    clearUploadPreview();
    selectedUpload = file;
    const preview = $("#filePreview");
    if (file.type.startsWith("image/")) {
      selectedPreviewUrl = URL.createObjectURL(file);
      const image = document.createElement("img");
      image.src = selectedPreviewUrl;
      image.alt = "Xem trước ảnh chứng chỉ";
      preview.append(image);
    }
    const label = document.createElement("span");
    label.textContent = `✓ ${file.name} · ${(file.size / 1024 / 1024).toFixed(2)} MB`;
    preview.append(label);
    preview.classList.remove("hidden");
  }

  function submitCertificate(event) {
    event.preventDefault();
    const student = getStudent(currentStudentId);
    const type = $("#submitType").value;
    const expiry = $("#submitExpiry").value;
    const score = Number($("#submitScore").value);
    const rule = getRule(student, type);
    const alertBox = $("#formAlert");
    alertBox.classList.remove("hidden", "error");
    if (!student || !type) {
      alertBox.classList.add("error");
      alertBox.textContent = "Vui lòng chọn đầy đủ thông tin sinh viên và loại chứng chỉ.";
      return;
    }
    if (expiry < isoDate()) {
      alertBox.classList.add("error");
      alertBox.textContent = "Chứng chỉ đã hết hạn. Vui lòng kiểm tra ngày hết hạn trước khi gửi.";
      return;
    }
    if (!selectedUpload) {
      alertBox.classList.add("error");
      alertBox.textContent = "Vui lòng đính kèm ảnh hoặc PDF chứng chỉ.";
      return;
    }
    const duplicate = state.records.some((record) => record.number.toLowerCase() === $("#submitNumber").value.trim().toLowerCase());
    if (duplicate) {
      alertBox.classList.add("error");
      alertBox.textContent = "Số hiệu chứng chỉ đã tồn tại trong hệ thống. Vui lòng kiểm tra lại.";
      return;
    }
    if (score < Number(rule.score)) {
      alertBox.textContent = `Lưu ý: điểm ${score} thấp hơn mức chuẩn ${type} ${rule.score}. Hồ sơ vẫn được tiếp nhận để chuyên viên xem xét.`;
    } else {
      alertBox.textContent = `Thông tin hợp lệ. Mức chuẩn tham chiếu: ${type} ${rule.score}+; hồ sơ sẽ được chuyển đến Phòng Đào tạo.`;
    }
    const idNumber = String(state.records.length + 143).padStart(4, "0");
    const record = {
      id: `HS-${today.getFullYear()}-${idNumber}`,
      studentId: student.id,
      type,
      number: $("#submitNumber").value.trim(),
      score,
      listening: $("#scoreListening").value ? Number($("#scoreListening").value) : null,
      speaking: $("#scoreSpeaking").value ? Number($("#scoreSpeaking").value) : null,
      reading: $("#scoreReading").value ? Number($("#scoreReading").value) : null,
      writing: $("#scoreWriting").value ? Number($("#scoreWriting").value) : null,
      examDate: $("#submitExamDate").value,
      expiry,
      issuer: $("#submitIssuer").value.trim(),
      submittedAt: isoDate(),
      status: "pending",
      fileName: selectedUpload.name
    };
    state.records.push(record);
    if (!saveState()) {
      state.records.pop();
      return;
    }
    $("#certificateForm").reset();
    clearUploadPreview();
    $("#formAlert").classList.add("hidden");
    updateScoreHint();
    renderAll();
    showToast("Đã gửi hồ sơ thành công. Bạn có thể theo dõi tiến độ tại Lịch sử hồ sơ.");
  }

  function bindEvents() {
    $("#sideNav").addEventListener("click", (event) => {
      const link = event.target.closest("[data-page]");
      if (link) openPage(link.dataset.page);
    });
    $$("[data-goto]").forEach((button) => button.addEventListener("click", (event) => {
      event.preventDefault();
      openPage(button.dataset.goto);
    }));
    $$(".role-option").forEach((button) => button.addEventListener("click", () => switchRole(button.dataset.role)));
    $("#mobileMenu").addEventListener("click", () => $("#sidebar").classList.toggle("open"));
    $("#studentAccount").addEventListener("change", (event) => {
      currentStudentId = event.target.value;
      clearUploadPreview();
      $("#certificateForm").reset();
      $("#formAlert").classList.add("hidden");
      updateScoreHint();
      renderStudentPortal();
      $("#userDisplayName").textContent = currentRole === "student" ? getStudent(currentStudentId)?.name : "Nguyễn Thu Hà";
      if (currentRole === "student") $(".avatar").textContent = initials(getStudent(currentStudentId)?.name || "SV");
    });
    ["recordSearch", "facultyFilter", "cohortFilter", "typeFilter", "statusFilter"].forEach((id) => $(`#${id}`).addEventListener(id === "recordSearch" ? "input" : "change", renderRecords));
    ["studentSearch", "studentFacultyFilter", "studentCohortFilter", "studentStatusFilter"].forEach((id) => $(`#${id}`).addEventListener(id === "studentSearch" ? "input" : "change", renderStudents));
    $("#quickSearch").addEventListener("input", (event) => {
      const value = event.target.value.trim();
      if (value) {
        openPage("records");
        $("#recordSearch").value = value;
        renderRecords();
      }
    });
    document.addEventListener("keydown", (event) => {
      if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === "k") {
        event.preventDefault();
        $("#quickSearch").focus();
      }
      if (event.key === "Escape") {
        ["verificationModal", "policyModal"].forEach((id) => setModalVisible(id, false));
      }
    });
    $("#refreshDashboard").addEventListener("click", () => {
      renderAll();
      showToast("Dữ liệu tổng quan đã được cập nhật.");
    });
    $("#recordsTable").addEventListener("click", (event) => {
      const button = event.target.closest("[data-process]");
      if (button) openVerification(button.dataset.process);
    });
    $("#recentRecords").addEventListener("click", (event) => {
      const button = event.target.closest("[data-process]");
      if (button) openVerification(button.dataset.process);
    });
    $("#exportRecords").addEventListener("click", () => downloadCsv("ho-so-chung-chi.csv", [
      ["Mã hồ sơ", "MSSV", "Họ tên", "Lớp", "Khoa", "Khóa", "Chứng chỉ", "Số hiệu", "Điểm", "Ngày hết hạn", "Trạng thái"],
      ...getFilteredRecords().map((record) => {
        const student = getStudent(record.studentId) || {};
        return [record.id, student.id, student.name, student.className, student.faculty, student.cohort, record.type, record.number, record.score, record.expiry, statusText[record.status]];
      })
    ]));
    $("#exportUnpassed").addEventListener("click", () => {
      const unpassed = state.students.filter((student) => !studentHasPassed(student.id));
      downloadCsv("sinh-vien-chua-dat-chuan-ngoai-ngu.csv", [
        ["MSSV", "Họ tên", "Lớp", "Khoa", "Ngành", "Khóa", "Năm học", "Tình trạng CĐR"],
        ...unpassed.map((student) => [student.id, student.name, student.className, student.faculty, student.major, student.cohort, student.year, "Chưa đạt CĐR"])
      ]);
    });
    $("#clearFilters").addEventListener("click", () => {
      ["recordSearch", "facultyFilter", "cohortFilter", "typeFilter", "statusFilter"].forEach((id) => { $(`#${id}`).value = ""; });
      renderRecords();
    });
    $("#approveRecord").addEventListener("click", () => {
      const record = state.records.find((item) => item.id === currentRecordId);
      if (!record) return;
      const student = getStudent(record.studentId);
      const rule = getRule(student, record.type);
      const duplicate = state.records.some((other) => other.id !== record.id && other.number.toLowerCase() === record.number.toLowerCase());
      if (duplicate) return showToast("Không thể phê duyệt: số hiệu chứng chỉ đang bị trùng.", true);
      if (record.expiry < isoDate() || Number(record.score) < Number(rule.score)) return showToast("Không thể công nhận: chứng chỉ đã hết hạn hoặc chưa đạt mức chuẩn.", true);
      updateRecordStatus("passed");
    });
    $("#requestOriginal").addEventListener("click", () => updateRecordStatus("original", "Vui lòng xuất trình chứng chỉ bản gốc tại Phòng Đào tạo để hậu kiểm."));
    $("#rejectRecord").addEventListener("click", () => {
      const wrap = $("#rejectReasonWrap");
      if (wrap.classList.contains("hidden")) {
        wrap.classList.remove("hidden");
        $("#rejectReason").focus();
        return;
      }
      const selection = $("#rejectReason").value;
      const reason = selection === "other" ? $("#customRejectReason").value.trim() : selection;
      if (!reason) {
        showToast("Vui lòng chọn hoặc nhập lý do từ chối.", true);
        return;
      }
      updateRecordStatus("rejected", reason);
    });
    $("#rejectReason").addEventListener("change", (event) => $("#customRejectReason").classList.toggle("hidden", event.target.value !== "other"));
    $("#zoomIn").addEventListener("click", () => { zoom = Math.min(150, zoom + 10); $("#zoomLabel").textContent = `${zoom}%`; $("#certificateMock").style.transform = `scale(${zoom / 100}) rotate(${rotation}deg)`; });
    $("#zoomOut").addEventListener("click", () => { zoom = Math.max(70, zoom - 10); $("#zoomLabel").textContent = `${zoom}%`; $("#certificateMock").style.transform = `scale(${zoom / 100}) rotate(${rotation}deg)`; });
    $("#rotateDoc").addEventListener("click", () => { rotation = (rotation + 90) % 360; $("#certificateMock").style.transform = `scale(${zoom / 100}) rotate(${rotation}deg)`; });
    $("#addPolicy").addEventListener("click", () => openPolicyModal());
    $("#policiesTable").addEventListener("click", (event) => {
      const edit = event.target.closest("[data-edit-policy]");
      const remove = event.target.closest("[data-delete-policy]");
      if (edit) openPolicyModal(state.policies.find((policy) => policy.id === edit.dataset.editPolicy));
      if (remove) {
        const policy = state.policies.find((item) => item.id === remove.dataset.deletePolicy);
        if (!policy) return;
        if (!window.confirm(`Xóa mức chuẩn ${policy.type} ${policy.cohort} - ${policy.major}?`)) return;
        const previousPolicies = state.policies;
        state.policies = state.policies.filter((item) => item.id !== policy.id);
        if (!saveState()) {
          state.policies = previousPolicies;
          return;
        }
        renderAll();
        showToast("Đã xóa mức chuẩn.");
      }
    });
    $("#policyForm").addEventListener("submit", (event) => {
      event.preventDefault();
      const data = { cohort: $("#policyCohort").value, major: $("#policyMajor").value, type: $("#policyType").value, score: Number($("#policyScore").value), subscore: Number($("#policySubscore").value) || 0, validity: Number($("#policyValidity").value) };
      const duplicate = state.policies.some((policy) => policy.id !== editingPolicyId && policy.cohort === data.cohort && policy.major === data.major && policy.type === data.type);
      if (duplicate) {
        showToast("Đã có mức chuẩn cho khóa, ngành và chứng chỉ này.", true);
        return;
      }
      const previousPolicies = state.policies.map((policy) => ({ ...policy }));
      if (editingPolicyId) {
        Object.assign(state.policies.find((policy) => policy.id === editingPolicyId), data);
      } else {
        state.policies.push({ id: `P-${Date.now()}`, ...data });
      }
      if (!saveState()) {
        state.policies = previousPolicies;
        return;
      }
      setModalVisible("policyModal", false);
      renderAll();
      showToast(editingPolicyId ? "Đã cập nhật mức chuẩn." : "Đã thêm mức chuẩn.");
    });
    $$("[data-close-modal]").forEach((button) => button.addEventListener("click", () => {
      setModalVisible("verificationModal", false);
      setModalVisible("policyModal", false);
    }));
    $$(".modal-backdrop").forEach((backdrop) => backdrop.addEventListener("click", (event) => {
      if (event.target === backdrop) setModalVisible(backdrop.id, false);
    }));
    $("#submitType").addEventListener("change", () => {
      updateScoreHint();
      calculateTotalFromComponents();
    });
    ["scoreListening", "scoreSpeaking", "scoreReading", "scoreWriting"].forEach((id) => $(`#${id}`).addEventListener("input", calculateTotalFromComponents));
    $("#certificateForm").addEventListener("submit", submitCertificate);
    $("#certificateFile").addEventListener("change", (event) => showUpload(event.target.files[0]));
    ["dragenter", "dragover"].forEach((eventName) => $("#uploadZone").addEventListener(eventName, (event) => {
      event.preventDefault();
      $("#uploadZone").classList.add("dragging");
    }));
    ["dragleave", "drop"].forEach((eventName) => $("#uploadZone").addEventListener(eventName, (event) => {
      event.preventDefault();
      $("#uploadZone").classList.remove("dragging");
    }));
    $("#uploadZone").addEventListener("drop", (event) => showUpload(event.dataTransfer.files[0]));
    $("#notificationButton").addEventListener("click", () => {
      const count = state.records.filter((record) => record.status === "pending").length;
      showToast(`${count} hồ sơ đang chờ Phòng Đào tạo xử lý.`);
    });
  }

  state = loadState();
  initFilters();
  bindEvents();
  renderAll();
  updateScoreHint();
  const dateLabel = new Intl.DateTimeFormat("vi-VN", { weekday: "long", day: "numeric", month: "long", year: "numeric" }).format(today);
  $(".page-view[data-view='dashboard'] .eyebrow").textContent = dateLabel.toLocaleUpperCase("vi");
})();
