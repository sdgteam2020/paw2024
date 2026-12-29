let TimeStampForcheckdate = new Date();

$(document).ready(function () {

    $("#searchBox").select2({
        dropdownParent: $('#ProjFwd') // or the container div of your popup
    });
    $("#ddlfwdCCTo").select2({
        maximumSelectionLength: 6,
        placeholder: "CC cannot have more than 6 stakeholders!",
        dropdownParent: $('#ProjFwd'), // or the container div of your popup
        language: {
            maximumSelected: function (args) {
                return "You can only select a maximum of 6 stakeholders.";
            }
        }
    });

    mMsaterfwdStage(0, "ddlfwdStage", 5, 0)

    $("#ddlfwdStage").change(function () {
       
        mMsaterStage(0, "ddlfwdSubStage", 6, $("#ddlfwdStage").val(), $("SpnStakeHolderId").html())
    });


    $("#ddlfwdSubStage").change(function () {

        mMsater(0, "ddlfwdAction", 7, $("#ddlfwdSubStage").val())
    });
    mMsaterFwdTo(0, "ddlfwdFwdTo", 8, 0, $("#SpnFwdStakeHolderId").html(), 0, "");
    $("#ddlfwdTo").change(function () {
        $("#ddlfwdCCTo").val("");
        mMsaterFwdTo(0, "ddlfwdCCTo", 8, 0, $("#SpnFwdStakeHolderId").html(), 0, "");
    });
    $("#toggleCcBtn").click(function () {

        $(".ProjectsCCFwd").removeClass("d-none")

    });

    $("#ddlfwdFwdTo").change(function () {

        let selectedText = $(this).find("option:selected").text().trim();

        if ($(this).val() === "More") {

            $('.FwdDropdown')
                .removeClass('col-md-6')
                .addClass('col-md-3');

            $('.ProjectsFwdUnit')
                .removeClass('d-none col-md-6 col-md-4')
                .addClass('col-md-3');

            if (selectedText === "More") {
                mMsater(0, "searchBox", 12, 0);
            }

        } else {

            $('.FwdDropdown')
                .removeClass('col-md-3')
                .addClass('col-md-6');

            $('.ProjectsFwdUnit').addClass('d-none');
        }
    });
    $(document).on("click", ".btn-Undo",function () {
        
        let projectName = $(this).closest("tr").find("a").data("proj-name");
        IsReadInbox($(this).closest("tr").find(".SpnCurrentpsmId").html());

        let words = projectName.split(" ");
        let shortProjName = words.length > 6 ? words.slice(0, 4).join(" ") + "..." : projectName;

     

        Swal.fire({
            title: `Enter Pull Back Remarks: ${shortProjName}`, // your dynamic title
            input: 'text',
            showCancelButton: true,
            confirmButtonText: 'OK',
            cancelButtonText: 'Cancel',

            
           

            preConfirm: (login) => {
                if (!login) {
                    Swal.showValidationMessage(`Please enter remarks for project: ${shortProjName}`);
                }
            },

            allowOutsideClick: () => !Swal.isLoading()
        }).then((result) => {
            if (result.isConfirmed) {

                PullBAckProject($(this).closest("tr").find(".SpnCurrentProjId").html(), $(this).closest("tr").find(".SpnCurrentpsmId").html(), result.value, $(this).closest("tr").find("#SpnprojectStageId").html());
                UndoNotification($(this).closest("tr").find(".SpnCurrentProjId").html(), 2, $(this).closest("tr").find("#SpnprojectToUnitId").html());

             

            }
        });
    });
    $(document).on('click', ".btn-FwdHistorySent",function () {

        let projName = $(this).data('proj-name');
        let words = projName.split(" ");
        let shortProjName = words.length > 6 ? words.slice(0, 6).join(" ") + "..." : projName;
        let finalTitle = "Proj Name: " + projName;
        $('.lblHistory').text(finalTitle);
        $('#ProjFwdHistory').modal('show');

        GetProjectMovHistory($(this).closest("tr").find(".SpnCurrentProjId").html());



    });
    $(document).on('click', ".btn-FwdHistory",function () {
       
        let projName = $(this).data('proj-name');
        let words = projName.split(" ");
        let shortProjName = words.length > 6 ? words.slice(0, 6).join(" ") + "..." : projName;
        let finalTitle = "Proj Name: " + projName;
     
        $('.lblHistory').text(finalTitle);  

        $('#ProjFwdHistory').modal('show');
        GetProjectMovHistory($(this).closest("tr").find(".SpnCurrentProjId").html());
        
        IsReadInbox($(this).closest("tr").find(".SpnCurrentpsmId").html());
        if ($(this).closest("tr").find(".IsccForRemoveRow").html() == "Cc") {
            $(this).closest('tr').remove();
        }
        $(this).closest("tr").removeClass("bold-text")
        setTimeout(function () {

            InboxNotificationCount();
        }, 500)

    });
    $(document).on('hidden.bs.modal', '.modal', function () {
        $('.modal-backdrop').remove();
        $('body').removeClass('modal-open');
    });

    $(document).on("click", ".btn-Obsn",function () {

        let projNameDetail = $(this).data('proj-name') + " " + "Move Details"
        let projName = $(this).data('proj-name');
        let words = projName.split(" ");
        let shortProjName = words.length > 6 ? words.slice(0, 6).join(" ") + "..." : projName;
        let finalTitle = "Proj Name: " + projNameDetail;
        $('#fwdModal').text(finalTitle);
        $('.fwdtitle').text(projNameDetail);

        mMsaterfwdStage($(this).closest("tr").find("#SpnStageId").html(), "ddlfwdStage", 5, 0, 2,1)
        mMsaterStage($(this).closest("tr").find("#SpnTimeStatusId").html(), "ddlfwdSubStage", 6, $(this).closest("tr").find("#SpnStageId").html(), $(".SpnStakeHolderId").html())

        
        mMsater($(this).closest("tr").find("#SpnTimeActionId").html(), "ddlfwdAction", 7, $(this).closest("tr").find("#SpnTimeStatusId").html())
        mMsaterFwdTo($(this).closest("tr").find("#SpnTimeToUnitId").html(), "ddlfwdFwdTo", 8, 0, $(this).closest("tr").find(".SpnStakeHolderId").html(), 0, "");
        mMsaterFwdTo(0, "ddlfwdCCTo", 8, 0, $(this).closest("tr").find(".SpnStakeHolderId").html(), 0, "");
        $("#spanFwdCurrentPslmId").html($(this).closest("tr").find(".SpnCurrentpsmId").html())
        $("#spanFwdProjectId").html($(this).closest("tr").find(".SpnCurrentProjId").html())
        $("#SpnFwdStakeHolderId").html($(this).closest("tr").find(".SpnStakeHolderId").html())


        $('#ProjFwd').modal('show');

        $(".Fwdtitle").html("Projects Obsn To Unit");

        $(".ProjectsFwd").removeClass("d-none");
        $(".Attmenthistory").addClass("d-none");


        let pad = "00";
        let datef2 = new Date();

        let months = "" + (datef2.getMonth() + 1);
        let days = "" + datef2.getDate();
        let monthsans = pad.substring(0, pad.length - months.length) + months;
        let dayans = pad.substring(0, pad.length - days.length) + days;
        let year = datef2.getFullYear();
        let hh = pad.substring(0, pad.length - `${datef2.getHours()}`.length) + `${datef2.getHours()}`;
        let mm = pad.substring(0, pad.length - `${datef2.getMinutes()}`.length) + `${datef2.getMinutes()}`;
        let todayDate = `${year}-${monthsans}-${dayans}`;

        fetchServerDate().then(function (S) {


            $('#TimeStampToProjfwd').attr('type', 'datetime-local');
            $('#TimeStampToProjfwd').val(S.todayDateTime); // Set today's date
            $('#TimeStampToProjfwd').prop('disabled', true); // Freeze input


        });
    });

    $(".ProjName").click(function () {
        IsReadInbox($(this).closest("tr").find(".SpnCurrentpsmId").html());
        InboxNotificationCount()
        $(this).closest("tr").removeClass("bold-text")
        location.reload();

    });
    $("#btn-ibutton").click(function () {
        $('#Projibutton').modal('show');
    });
    $("#btnFwdNext").click(function () {

        if ($('#ddlfwdFwdTo').val() === 'More' && !$('#searchBox').val()) {
            alert("Please Select Send Unit To");
            return false;
        }
        let remarkslength = $("#Reamarks").val().length;       // length of text
        let attCount = $("#pdfFileInput")[0].files.length;

        if (remarkslength != 0 && attCount != 0) {
            Swal.fire({

                text: "Please Click On Upload File Button",
                icon: "warning",

                confirmButtonColor: "#3085d6",
                cancelButtonColor: "#d33",
                confirmButtonText: "OK"
            })
            return false;
        }

        let requiredFields = $('#ProjFwd').find('.requiredField');
        let allFieldsComplete = true;
        requiredFields.each(function (index) {
            if (this.value.length == 0) {
                $(this).addClass('is-invalid');
                allFieldsComplete = false;
            } else {
                $(this).removeClass('is-invalid');
            }
        });


        if (allFieldsComplete) {

            CheckFwdCondition();

        }
    });
    $(document).on('click', '#btnAttchMultiforpsmid', function () {

     

        requiredFields = $('#ProjFwd').find('.requiredFieldAttch');


        let allFieldsComplete = true;
        requiredFields.each(function (index) {
            if (this.value.length == 0) {
                $(this).addClass('is-invalid');
                allFieldsComplete = false;
            } else {
                $(this).removeClass('is-invalid');
            }
        });
        if (allFieldsComplete) {
            Swal.fire({
                title: "Are you sure?",
                text: "Do you Want Upload Pdf File",
                icon: "warning",
                showCancelButton: true,
                confirmButtonColor: "#3085d6",
                cancelButtonColor: "#d33",
                confirmButtonText: "Yes, Upload it!"
            }).then((result) => {
                if (result.isConfirmed) {

                    $('.uploadLoader').removeClass('d-none')
                    setTimeout(function () {

                        AttOnFWD()
                    }, 1000)
                  
                }
            });
        }
    });

 
});







$(".btnFwdConfirm").off().on("click", async function (e) {
    e.preventDefault(); // stop default click


    const result = await Swal.fire({
        icon: 'warning',
        title: 'Confirmation',
        html: 'Do you want to continue?',
        showCancelButton: true,
        confirmButtonText: 'Yes',
        cancelButtonText: 'No',
        reverseButtons: true
    });

    if (!result.isConfirmed) return; // ❌ NO → stop here
    const urlParams = new URLSearchParams(window.location.search);
    let psmid;

    if (urlParams.get('Type') === 'XRDC') {
        psmid = urlParams.get('psmid');
    } else {
        psmid = $("#spanFwdCurrentPslmId").html();
    }

    let ddlaction = $("#ddlfwdAction option:selected").text();
    let generatedPdf = null;

    if (ddlaction === "Approved / Completed" && $('#ddlfwdStage').val() == 3  && parseInt($('#ddlfwdSubStage').val()) != 33) {
        generatedPdf = await getGeneratedPdfLogSignFromPreview();
    }
  
    SaveFwdTo(psmid, generatedPdf, allAttachments);
});


let generatedPdfBlob = null;




function CheckFwdCondition(CurrentPslmId) {

    const userdata = {
        "ProjId": $("#spanFwdProjectId").html(),
        "StatusId": $("#ddlfwdSubStage").val(),
        "Actionsname": $("#ddlfwdAction option:selected").text(),
     
    };
    let encrypted_payload = encryptData(userdata)
    $.ajax({
        url: '/Projects/CheckFwdCondition',
        type: 'POST',
        data: { encrypted_payload: encrypted_payload },
        success: handleFwdConditionSuccess
    });
}

// 🔹 MAIN HANDLER
function handleFwdConditionSuccess(response) {

    initFwdUI();

    if (response == null) return;

    if (response === true) {
        handleAlreadyProcessed();
        return;
    }

    handleValidForwardFlow();
}

// 🔹 INIT UI
function initFwdUI() {
    $('.FwdDropdown').addClass('col-md-6');
    $('.ProjectsFwdUnit').addClass('d-none');
    $("#searchBox").hide();
}

// 🔹 ALREADY PROCESSED CASE
function handleAlreadyProcessed() {
    const subStage = $("#ddlfwdSubStage").val();

    const msg = subStage != 1
        ? "Sub Stage Already Approved / Completed!"
        : "Project Already Sent For Comments!";

    Swal.fire({
        icon: "error",
        title: "Oops...",
        text: msg
    });
}

// 🔹 MAIN FLOW
function handleValidForwardFlow() {

    const substage = $("#ddlfwdSubStage").val();
    const ddlaction = $("#ddlfwdAction option:selected").text();
    const ddlRemarks = $("#txtRemarksfwd").val();
    const Projid = parseInt($("#spanFwdProjectId").html());

    setupAttachmentUI();

    if (shouldGenerateCertificate(ddlaction)) {
        generateCertificate(substage, ddlaction, ddlRemarks, Projid);
    } else {
        hideCertificatePreview();
    }

    buildPreviewGrid();
    CheckforPreviousapprovals();
}

// 🔹 UI SETUP
function setupAttachmentUI() {
    $(".Fwdtitle").html("Projects Attch Details");
    $(".ProjectsFwd").addClass("d-none");
    $(".Attmenthistory").removeClass("d-none");
}

// 🔹 CERTIFICATE CONDITION
function shouldGenerateCertificate(ddlaction) {
    return ddlaction === "Approved / Completed"
        && $('#ddlfwdStage').val() == 3
        && parseInt($('#ddlfwdSubStage').val()) != 33;
}

// 🔹 GENERATE CERTIFICATE
function generateCertificate(substage, ddlaction, ddlRemarks, Projid) {

    $('.uploadLoader').removeClass('d-none');
    $("#btnlogsign, #btnDigitalsign").removeClass("d-none");
    $("#btnconfirm").addClass("d-none");

    $(".previewcertificateAttment").removeClass("d-none");
    adjustPreviewLayout();
    let Certdetails =
    {
        substage: substage,
        ddlaction: ddlaction,
        ddlRemarks: ddlRemarks,
        Projid: Projid
    }

  
    let encryptedpayload = encryptData(Certdetails);

    console.log(encryptedpayload);
    $.ajax({
        url: "/Certificate/GenerateCertificate",
        type: "GET",
      data: { encryptdata: encryptedpayload }, // ✅ important
        success: handleCertificateResponse
    });
}

// 🔹 CERTIFICATE RESPONSEE:
// 🔹 CERTIFICATE RESPONSE

function handleCertificateResponse(response) {
    $('.uploadLoader').addClass('d-none');

    if (!response) {
        Swal.fire({ icon: "error", title: "Oops...", text: "Certificate not Generated" });
        return;
    }

    try {
        const byteCharacters = atob(response);
        const byteNumbers = new Uint8Array(byteCharacters.length);

        for (let i = 0; i < byteCharacters.length; i++) {
            byteNumbers[i] = byteCharacters.charCodeAt(i);
        }

        //const pdfBlob = new Blob([byteNumbers], { type: "application/pdf" });
        generatedPdfBlob = new Blob([byteNumbers], { type: "application/pdf" });
        window._currentPdfBlobUrl = URL.createObjectURL(generatedPdfBlob);

        // ✅ Ensure container exists before rendering
        if (!$('#Certificatepreview').length) {
            console.error("Container not found");
            return;
        }

        renderPdfToCanvases(byteNumbers.buffer);

    } catch (err) {
        console.error("PDF render error:", err);
        Swal.fire({ icon: "error", title: "Error", text: "Failed to render PDF" });
    }
}

// 🔹 RENDER PDF PAGES AS CANVASES (no inline styles)

async function renderPdfToCanvases(arrayBuffer) {

    const $container = $("#Certificatepreview");
    $container.html('<div id="pdfPagesWrap"></div>');

    const wrap = document.getElementById("pdfPagesWrap");

    try {
        const pdfjs = window.pdfjsLib ?? await import("/lib/pdfjs/build/pdf.mjs");
        pdfjs.GlobalWorkerOptions.workerSrc = "/lib/pdfjs/build/pdf.worker.mjs";
        const pdf = await pdfjs.getDocument({ data: arrayBuffer }).promise;

        for (let pageNum = 1; pageNum <= pdf.numPages; pageNum++) {

            const page = await pdf.getPage(pageNum);

            const containerWidth = $container.width() - 32;

            const baseViewport = page.getViewport({ scale: 1 });
            const scale = containerWidth / baseViewport.width;

            const viewport = page.getViewport({ scale });

            const canvas = document.createElement("canvas");
            const context = canvas.getContext("2d");

            canvas.width = viewport.width;
            canvas.height = viewport.height;

            wrap.appendChild(canvas);

            await page.render({
                canvasContext: context,
                viewport: viewport
            }).promise;
        }

    } catch (error) {
        console.error("Render error:", error);
    }
}

// 🔹 DOWNLOAD PDF
function downloadPdf() {
    if (!window._currentPdfBlobUrl) return;
    const a = document.createElement("a");
    a.href = window._currentPdfBlobUrl;
    a.download = "Certificate.pdf";
    a.click();
}


// 🔹 HIDE CERT
function hideCertificatePreview() {
    $(".previewcertificateAttment").addClass("d-none");
    $('.uploadLoader').addClass('d-none');
    adjustPreviewLayout();
}

// 🔹 PREVIEW GRID
function buildPreviewGrid() {

    const legapproval = $("#spanLegacyApproval").html();

    const rows = [
        { label: "To", value: projectMoveData.fwdTo.id != "More" ? projectMoveData.fwdTo.text : projectMoveData.sentToUnit.text, icon: "fa-user" },
        { label: "CC", value: projectMoveData.ccList.map(c => c.text).join(", ") || "-", icon: "fa-users" },
        { label: "Stage", value: projectMoveData.stage.text || "-", icon: "fa-project-diagram" },
        { label: "Sub Stage", value: projectMoveData.subStage.text || "-", icon: "fa-layer-group" },
        { label: "Action", value: projectMoveData.action.text || "-", icon: "fa-tasks" },
        { label: "Remarks", value: projectMoveData.remarks || "-", icon: "fa-comment-dots" }
    ];

    if (legapproval === "True") {
        rows.push({
            label: "Date Of FWD",
            value: projectMoveData.fwdDate || "-",
            icon: "fa-calendar-alt"
        });
    }

    const html = rows.map(buildPreviewCard).join('');
    $("#previewGrid").html(html);
}

// 🔹 CARD
function buildPreviewCard(row) {
    return `
    <div class="col-md-6 col-lg-4">
        <div class="glass-card h-100 p-4">
            <div class=" align-items-start">
                <div class="me-4 flex-shrink-0">
                    <div class="icon-circle d-flex align-items-center justify-content-center shadow-sm">
                        <i class="fas ${row.icon}"></i>
                    </div>
                </div>
                <div class="flex-grow-1">
                    <div class="label mb-2">${row.label}</div>
                    <div class="value">
                        ${row.value === "-" ? '<span class="placeholder">Not specified</span>' : row.value}
                    </div>
                </div>
            </div>
        </div>
    </div>`;
}

// 🔹 ERROR
function showError(msg) {
    Swal.fire({
        icon: "error",
        title: "Oops...",
        text: msg
    });
}


function adjustPreviewLayout() {
  
    if ($('.previewcertificateAttment').hasClass('d-none')) {
        $('.adjustsizeofdive')
            .removeClass('col-md-6')
            .addClass('col-md-12');
        $('.btnhideenonfwd').addClass('d-none');

    } else {
        $('.adjustsizeofdive')
            .removeClass('col-md-12')
            .addClass('col-md-6');
        $('#btnconfirm').addClass('d-none')
        $('.btnhideenonfwd').removeClass('d-none');
    }
}


function SaveFwdTo(CurrentPslmId, generatedPdf, allAttachments) {
    debugger;
    const TimeStamps = getTimeStamp();
    if (!TimeStamps) return;

    const fwdunitid = getForwardUnitId();
    const tocc = $("#ddlfwdCCTo").val();

    if (isSameUnit(fwdunitid, tocc)) return;

    const formData = buildFormData(CurrentPslmId, TimeStamps, fwdunitid, generatedPdf, allAttachments);
   
    if (!validateFileSize(allAttachments)) return;

  
    sendAjax(formData);
}

// 🔹 TIME HANDLING
function getTimeStamp() {
    let dateValue = $("#TimeStampToProjfwd").val();
    let type = $('#TimeStampToProjfwd').attr('type');
    let currentDate = new Date();

    if (!dateValue) {
        alert(type === 'date' ? 'Please select a date .' : 'Please select date and time.');
        return null;
    }

    if (type === 'date') {
        let currentTime = currentDate.toTimeString().split(' ')[0];
        return dateValue + ' ' + currentTime;
    }

    if (type === 'datetime-local') {
        return dateValue.replace('T', ' ');
    }

    return null;
}

// 🔹 UNIT
function getForwardUnitId() {
    return $("#ddlfwdFwdTo").val() !== 'More'
        ? $("#ddlfwdFwdTo").val()
        : $("#searchBox").val();
}

// 🔹 VALIDATION
function isSameUnit(fwdunitid, tocc) {
    for (let i = 0; i < tocc.length; i++) {
        if (fwdunitid === tocc[i]) {
            Swal.fire({
                icon: "error",
                title: "Oops...",
                text: "The 'To' Unit and 'CC' Unit must not be the same!",
            });
            return true;
        }
    }
    return false;
}

// 🔹 SANITIZE
function sanitizeFilename(name) {
    if (!name) return "safe_file";
    return name
        .replace(/[<>:"'|?*{}()[\]\\\/]/g, '_')
        .replace(/\.\./g, '_')
        .replace(/^\.+/, '')
        .substring(0, 120);
}

// 🔹 FORM DATA

function buildFormData(
    CurrentPslmId,
    TimeStamps,
    fwdunitid,
    generatedPdf,
    allAttachments) {
    try {
        debugger;
        let formData = new FormData();

        // NEW: Temporary FormData for existing helper functions
        let tempFormData = new FormData();

        // EXISTING: Prepare generated PDF
        appendGeneratedPdf(generatedPdf, allAttachments);

        // EXISTING: Prepare attachments
        appendAttachments(tempFormData, allAttachments);

        // EXISTING: Prepare CC units
        appendCC(tempFormData);

        // NEW: Collect CC IDs and attachment remarks
        let ccIds = [];
        let attachmentRemarks = {};

        for (let [key, value] of tempFormData.entries()) {

            // NEW: Normalize model-binding prefix
            let fieldName = key.replace(/^psmove\./i, "");

            // EXISTING: Keep PDF files in FormData
            if (value instanceof Blob) {

                formData.append(
                    `psmove.${fieldName}`,
                    value,
                    value.name || "generated.pdf"
                );

                continue;
            }

            // NEW: Collect CC IDs
            if (/^CcId(?:\[\d*\])?$/i.test(fieldName)) {

                let ccId = Number(value);

                if (!Number.isSafeInteger(ccId) || ccId <= 0) {

                    throw new Error("Invalid CC unit.");
                }

                ccIds.push(ccId);

                continue;
            }

            // NEW: Collect attachment remarks
            if (/^Attachments\[\d+\]\.Remarks$/i.test(fieldName)) {

                attachmentRemarks[fieldName] = value;

                continue;
            }

            // Reject unexpected metadata rather than silently losing it
            throw new Error("Unexpected attachment or CC field.");
        }

        // NEW: Prepare complete metadata payload
        let userdata = {

            "ProjId": $("#spanFwdProjectId").html(),

            "StatusActionsMappingId": $("#ddlfwdAction").val(),

            "Remarks": $("#txtRemarksfwd").val(),

            "ToUnitId": fwdunitid,

            "TimeStamp": TimeStamps,

            // NEW: Include CC IDs inside encrypted payload
            "CcId": ccIds,

            // NEW: Include attachment remarks
            "AttachmentRemarks": attachmentRemarks
        };

        // Encrypt complete metadata payload
        const encryptedData = encryptData(userdata);

        // Encrypt current PSM ID
        const encryptedCurrentPslmId = encryptData(CurrentPslmId);

        // NEW: Validate encryption result
        if (typeof encryptedData !== "string" ||
            !encryptedData.trim() ||
            typeof encryptedCurrentPslmId !== "string" ||
            !encryptedCurrentPslmId.trim()) {

            throw new Error("Encryption failed.");
        }

        // Send encrypted metadata
        formData.append("encryptedData", encryptedData);

        // Send encrypted current PSM ID
        formData.append("currentpsmid", encryptedCurrentPslmId);

        return formData;

    } catch (error) {

        console.error("buildFormData Error:", error);
        console.error("Error Message:", error.message);
        console.error("Stack Trace:", error.stack);


        Swal.fire({
            title: "Error!",
            text: "Unable to process forwarding request.",
            icon: "error"
        });

        return null;
    }
}


// 🔹 CC
function appendCC(formData) {
    let ccidvalue = $("#ddlfwdCCTo").val();

    if (Array.isArray(ccidvalue)) {
        ccidvalue.forEach((v, i) => formData.append(`Ccid[${i}]`, v));
    } else {
        formData.append("Ccid", ccidvalue);
    }
}

// 🔹 GENERATED PDF
function appendGeneratedPdf(generatedPdf, allAttachments) {
    if (generatedPdf) {
        let name = sanitizeFilename(generatedPdf.name || "generated.pdf");
        allAttachments.unshift({
            file: generatedPdf,
            remarks: $('#ddlfwdSubStage option:selected').text(),
            safeName: name
        });
    }
}

// 🔹 ATTACHMENTS
function appendAttachments(formData, allAttachments) {

    if (!allAttachments) return;

    allAttachments.forEach((att, i) => {

        if (!(att.file instanceof Blob)) {
            throw new Error("Invalid attachment file.");
        }

        let safeName = sanitizeFilename(
            att.safeName || att.file.name || `attachment_${i + 1}.pdf`
        );

        formData.append(
            `psmove.Attachments[${i}].File`,
            att.file,
            safeName
        );

        formData.append(
            `psmove.Attachments[${i}].Remarks`,
            att.remarks || ""
        );
    });
}

// 🔹 FILE SIZE
function validateFileSize(allAttachments) {
    const MAX = 10 * 1024 * 1024;

    if (!allAttachments) return true;

    for (let att of allAttachments) {
        if (att.file && att.file.size > MAX) {
            Swal.fire({
                icon: "error",
                title: "File too large",
                text: "Maximum file size is 10 MB per attachment."
            });
            return false;
        }
    }
    return true;
}


function sendAjax(formData) {

    // NEW: Do not submit if encryption failed
    if (!formData) {
        return;
    }

    $.ajax({

        url: '/Projects/FwdToProject',

        type: 'POST',

        data: formData,

        processData: false,

        contentType: false,

        headers: {
            'RequestVerificationToken':
                $('input[name="__RequestVerificationToken"]').val()
        },

        success: handleSuccess,

        error: handleError
    });
}


function handleSuccess(response) {

    if (response.status == false) {
        return Swal.fire({
            icon: "error",
            title: "Validation Error",
            html: response.message
        });
        return false;
    }
    if (!response) {
        return showError("No response received from server.");
    }

    // Validation error from ModelState
    if (response.type === 400) {
        let errorHtml = `<b>${response.message}</b><br><br>`;

        if (response.errors) {
            $.each(response.errors, function (field, messages) {
                errorHtml += `<b>${field}</b>: ${messages.join(", ")}<br>`;
            });
        }

        return Swal.fire({
            icon: "error",
            title: "Validation Error",
            html: errorHtml
        });
    }

    // Server exception object
    if (response.type === 500) {
        return showError(response.message || "Something went wrong.");
    }

    // Your numeric return codes
    if (response == -500) return showError("Decryption failed. Please refresh the page and try again.");
    if (response == -401) return showError("Session expired. Please login again.");
    if (response == -999) return showError("Invalid request data.");
    if (response == -12) return showError("Invalid PDF file. File signature does not match.");
    if (response == -11) return showError("Only PDF file is allowed.");
    if (response == -10) return showError("File size must be less than 10 MB.");
    if (response == 9) return showError("The 'To' Unit and 'CC' Unit must not be the same!");
    if (response == 6) return showError("Record Not Save!");
    if (response == -7) return showError("Please select Send to Unit");

    if (response == -4) {
        Swal.fire({
            icon: "error",
            title: "Oops...",
            text: "Another user from this unit has forwarded the project."
        }).then(() => location.reload());
        return;
    }

    if (response == -5) return showError("You cannot WL Project Before (ACG) Remote Test");
    if (response == -6) return showError("You cannot change the Stage before DDGIT Process");

    // Success object
    if (response.psmId) {
        $("#spanCurrentPslmId").html(response.psmId);
    }

    Swal.fire({
        position: "top-end",
        icon: "success",
        title: "Project Successfully Submitted..!",
        showConfirmButton: false,
        timer: 1500
    });

    $('#ProjFwd').modal('hide');
    setTimeout(() => location.reload(), 1500);
}

function handleError(xhr) {

    console.log("AJAX Error:", xhr);

    let msg = "An error occurred while submitting.";

    if (xhr.status === 400) {
        msg = "Invalid request.";
    }
    else if (xhr.status === 401) {
        msg = "Session expired. Please login again.";
    }
    else if (xhr.status === 403) {
        msg = "Unauthorized request.";
    }
    else if (xhr.status === 413) {
        msg = "File too large.";
    }
    else if (xhr.status === 500) {
        msg = "Server error occurred.";
    }

    Swal.fire({
        icon: "error",
        title: "Submission failed",
        text: msg
    });
}

function showError(msg) {
    Swal.fire({
        icon: "error",
        title: "Oops...",
        text: msg
    });
}

function PullBAckProject(ProjId, PslmId, UndoRemarks, StageId) {
    let userdata =
    {
        "ProjectId": ProjId,
        "PsmId": PslmId,
        "Remarks": UndoRemarks,
        "StageId": StageId


    };
    let encrypted_data = encryptData(userdata)

    
    $.ajax({
        url: '/Projects/PullBAckProject',
        type: 'POST',
        data: { encrypted_data: encrypted_data },
        headers: {
            'RequestVerificationToken': $('input[name="__RequestVerificationToken"]').val()
        },
        success: function (response) {
            if (response != null) {
                if (response == 2) {
                    location.reload();
                }
            }

        }
    });

}

function reset() {

    $("#ddlfwdStage").val('');
    $("#ddlfwdSubStage").val('');
    $("#ddlfwdAction").val('');
    $("#ddlfwdFwdTo").val('');
    $("#txtRemarksfwd").val('');
    $("#TimeStampToProjfwd").val('');
}
function IsReadInbox(psmId) {

    let userdata = {
        PsmId: psmId
    };

    let encrypted_data = encryptData(userdata);

    $.ajax({
        url: '/Projects/IsReadInbox',
        type: 'POST',
        data: {
            encrypted_data: encrypted_data,
            __RequestVerificationToken: $('input[name="__RequestVerificationToken"]').val()
        },
        success: function (response) {

        },
        error: function (xhr) {
            console.error("IsReadInbox request failed:", xhr.status);
        }
    });
}


let projectMoveData = {
    fwdTo: { id: "", text: "" },
    sentToUnit: { id: "", text: "" },
    ccList: [],
    stage: { id: "", text: "" },
    subStage: { id: "", text: "" },
    action: { id: "", text: "" },
    remarks: "",
    fwdDate: "",
    PDF: {
        remarks: "",
        attachment: ""
    },
};

$("body").on("change keyup", "#ddlfwdFwdTo, #searchBox, #ddlfwdCCTo, #ddlfwdStage, #ddlfwdSubStage, #ddlfwdAction, #txtRemarksfwd, #TimeStampToProjfwd,#pdfFileInput, #Reamarks", function () {

    const pdfFiles = $("#pdfFileInput")[0].files;
    const pdfList = pdfFiles.length > 0 ? Array.from(pdfFiles).map(f => f.name) : [];

    projectMoveData = {
        fwdTo: {
            id: $("#ddlfwdFwdTo").val(),
            text: $("#ddlfwdFwdTo option:selected").text()
        },
        sentToUnit: {
            id: $("#searchBox").val(),
            text: $("#searchBox option:selected").text()
        },
        ccList: $("#ddlfwdCCTo").val()
            ? $("#ddlfwdCCTo").val().map(id => ({
                id: id,
                text: $("#ddlfwdCCTo option[value='" + id + "']").text()
            }))
            : [],
        stage: {
            id: $("#ddlfwdStage").val(),
            text: $("#ddlfwdStage option:selected").text()
        },
        subStage: {
            id: $("#ddlfwdSubStage").val(),
            text: $("#ddlfwdSubStage option:selected").text()
        },
        action: {
            id: $("#ddlfwdAction").val(),
            text: $("#ddlfwdAction option:selected").text()
        },
        remarks: $("#txtRemarksfwd").val(),
        fwdDate: $("#TimeStampToProjfwd").val(),
      
    };
});


$('#btnEditMove').on('click', function () {
    $(".ProjectsFwd").removeClass("d-none");
    $(".Attmenthistory").addClass("d-none");
    $(".previewcertificateAttment").addClass("d-none");
    adjustPreviewLayout();
})


function CheckforPreviousapprovals() {
    let userdata = {
        "ProjId": $("#spanFwdProjectId").html(),
        "StatusId": $("#ddlfwdSubStage").val(),
        "Actionsid": $("#ddlfwdAction").val(),
    };

    let encryptdata = encryptData(userdata);
   
    $.ajax({
        url: '/Projects/CheckPreviousApprovals',
        type: 'POST',
        data: { encryptdata: encryptdata }, // ✅ FIX
        success: function (response) {
            
            if (response.message.result !== "OK") {

                Swal.fire({
                    icon: 'warning',
                    title: '<strong>Approval Pending!</strong>',
                    html: `
    <p>It is Recommended that approval Certificate be obtained from the following authorities prior to proceeding:</p>
   ${response.message.result}
  `,
                    confirmButtonText: 'OK',
                    confirmButtonColor: '#6f42c1'
                });
               

            }
            else {
            }
        },
        error: function () {
            Swal.fire("Error", "Something went wrong!", "error");
        }
    });
}



$(document).on('click', ".btn-Fwd",function () {
    openForwardModal(this, false);
});

function openForwardModal(btn, isFromMov) {
    
    let $btn = $(btn);
    let Isprocess = isFromMov
        ? $("#IsProcess").html().trim().toLowerCase() === "false"
        : $btn.closest("tr").find(".SpnprojectIsProcess").html().trim().toLowerCase() === "false";
    let date_type_raw = isFromMov
        ? $('#spnLatestActiontype').html()
        : $btn.data('date_type');

    let date_type = (String(date_type_raw).toLowerCase() === "approved" || String(date_type_raw).toLowerCase() === "true");

    fetchServerDate().then(function (S) {

        if (date_type) {
            $('#TimeStampToProjfwd')
                .attr('type', 'datetime-local')
                .attr('max', S.todayDateTime)
                .prop('disabled', false)
                .val(S.todayDateTime);
        } else {
            $('#TimeStampToProjfwd')
                .attr('type', 'datetime-local')
                .prop('disabled', true)
                .val(S.todayDateTime);
        }

        $('#TimeStampToProjfwd').focus();

        // ✅ ADD THIS ONLY (browser display fix)
        formatAndShowDate($('#TimeStampToProjfwd').val());
    });


    // ✅ Format function (dd-mm-yyyy HH:mm)
    function formatAndShowDate(val) {

        if (!val) return;

        let parts = val.split('T');
        if (parts.length < 2) return;

        let [y, m, d] = parts[0].split('-');
        let time = parts[1].substring(0, 5);

        let formatted = `${d}-${m}-${y} ${time}`;

        $('#TimeStampDisplay').text(formatted);
    }


    // ✅ Update display when user changes date
    $('#TimeStampToProjfwd').on('change', function () {
        formatAndShowDate(this.value);
    });
    $('.FwdDropdown').addClass('col-md-3 col-md-6');
    $('.ProjectsFwdUnit').addClass('d-none');

    $("#searchBox").val('').hide();
    TimeStampForcheckdate = new Date($(".TimeStampForcheckdate").html());
    let projName = isFromMov ? $('#spnprojname').text() : $btn.data('proj-name');
    let IsRevettedproject = isFromMov ? $('#spniswhite').text() : $btn.closest("tr").find("#SpnWhiteListed").html().trim()
  
    let words = projName.split(" ");

    $('#fwdModal').text("Proj Name: " + projName);
    $('.fwdtitle').text(projName + " Move Details");


    let stageId = isFromMov
        ? $("#SpnStagesid").html()
        : $btn.closest("tr").find("#SpnStageId").html();

    if (Isprocess) {

        mMsaterfwdStage(stageId, "ddlfwdStage", 5, 0, 1, 1);
    }
    else if (IsRevettedproject ==="Re-Vetted") {
       
        mMsaterfwdStage(stageId, "ddlfwdStage", 5, 0, 1, IsRevettedproject);
    }
    else {
        mMsaterfwdStage(stageId, "ddlfwdStage", 5, 0, 1);
    }
    let statusId = isFromMov
        ? $("#SpnStatusid").html()
        : $btn.closest("tr").find("#SpnTimeStatusId").html();

    let stakeholderId = isFromMov
        ? $('.SpnStakeHolderId').html()
        : $btn.closest("tr").find(".SpnStakeHolderId").html();

    mMsaterStage(statusId, "ddlfwdSubStage", 6, stageId, stakeholderId);

    let actionId = isFromMov
        ? $("#SpnActionsid").html()
        : $btn.closest("tr").find("#SpnTimeActionId").html();

    mMsater(actionId, "ddlfwdAction", 7, statusId);

    let fromUnitId = isFromMov
        ? $("#SpnFromUnitid").html()
        : $btn.closest("tr").find("#SpnTimeFromUnitId").html();

    mMsaterFwdTo(fromUnitId, "ddlfwdFwdTo", 8, 0, stakeholderId, 0, "");
    mMsaterFwdTo(0, "ddlfwdCCTo", 8, 0, stakeholderId, 0, "");


    let btntype = isFromMov == false ? true : false;
    let projid = isFromMov == true ? $('.ProjectcommentprojId').text() : $btn.closest("tr").find(".SpnCurrentProjId").html()
   
    $("#spanFwdProjectId").html(projid)

    if (btntype == true) {

        $("#spanFwdCurrentPslmId").html($btn.closest("tr").find(".SpnCurrentpsmId").html())
        $("#SpnFwdStakeHolderId").html($btn.closest("tr").find(".SpnStakeHolderId").html())
        $("#spanLegacyApproval").html($btn.closest("tr").find("#SpnApprove").html())
        IsReadInbox($btn.closest("tr").find(".SpnCurrentpsmId").html());
        $btn.closest("tr").removeClass("bold-text")
        setTimeout(function () {

            InboxNotificationCount();
        }, 200)

    }
    $("#AttBody").html("<tr><td class='text-center' colspan=5>No Record Found</td></tr>");
    $('#ProjFwd').modal('show');
    $(".Fwdtitle").html("Projects Move Details");
    $(".ProjectsFwd").removeClass("d-none");
    $(".Attmenthistory").addClass("d-none");
    adjustPreviewLayout()
}



$('#btnDigitalsign').on('click', function (e) {
    e.preventDefault(); // stop default click
  
    Swal.fire({
        icon: 'warning',
        title: 'Confirmation',
        html: 'Do you want to continue?',
        showCancelButton: true,
        confirmButtonText: 'Yes',
        cancelButtonText: 'No',
        reverseButtons: true
    }).then((result) => {

        if (result.isConfirmed) {
            $('.uploadLoader').removeClass('d-none');
            SaveDocumentForTemp();
        }
      
    });
});


function SaveDocumentForTemp() {
   
    if (!generatedPdfBlob) {
        alert("PDF not generated");
        return;
    }

    let formData = new FormData();
    formData.append("pdfFile", generatedPdfBlob, "TempCertificate.pdf");

    $.ajax({
        url: "/Certificate/SaveTempPdf",
        type: "POST",
        data: formData,
        processData: false,
        contentType: false,
        success: function (res) {
            let pdfpath = res.tempPath
            DigitalSignByAPI(pdfpath);
           
        },
        error: function () {
            alert("Error saving temp PDF");
        }
    });
}


function DigitalSignByAPI(pdfpath) {
    
    GetThumbprint().then(function (tprint) {
        
        if (tprint == null) {
            $('.uploadLoader').addClass('d-none')
            Swal.fire({
                icon: 'warning',
                title: 'Token Required !',
                html: 'Hastakshar SEWA App not running/ not Installed !',
                confirmButtonText: 'OK'
            });
            return false;
        }
        else if (tprint == "404") {
            $('.uploadLoader').addClass('d-none')
            Swal.fire({
                icon: 'warning',
                title: 'Token Required !',
                html: 'Thumbprint not found, Please insert valid token !',
                confirmButtonText: 'OK'
            });
            return false;
        }
        let URL = '';
        sendPDFToServer(pdfpath, tprint);
       
    }).catch(function (error) {
        console.error('Failed to fetch thumbprint:', error);
    });
}
function GetThumbprint() {
    
    $('.uploadLoader').addClass('d-none');

    return $.ajax({
        url: 'https://dgisapp.army.mil:55102/Temporary_Listen_Addresses/FetchUniqueTokenDetails',
        type: 'GET',
        skipAntiForgery: true // this tells prefilter to skip adding the token
    }).then(function (response) {
        
        if (response && response.length > 0 && response[0].Thumbprint) {
            return response[0].Thumbprint;
        } else {
            return "404";
;        }
    }).catch(function (error) {
        console.error('Error fetching thumbprint:', error);
        return null;
    });
}

$('.btn-close').on('click', function () {
    $(".ProjectsFwd").removeClass("d-none");
    $(".Attmenthistory").addClass("d-none");
    $(".previewcertificateAttment").addClass("d-none");
    adjustPreviewLayout();
})


$(document).ready(function () {

    $('#pdfFileInput').on('change', function () {

        const file = this.files[0];
        if (!file) return;
        if (file.type !== "application/pdf") {
            Swal.fire({
                title: 'Invalid File!',
                text: 'Only PDF files are allowed.',
                icon: 'error',
                confirmButtonText: 'OK'
            });

            $(this).val(''); // reset file input
        }
    });

});

$('#TimeStampToProjfwd').on('input', function () {
    let input = $(this);
    let timestamp = getTimeStamp();
    let projid = $('#spanFwdProjectId').text();
   
    $.ajax({
        url: '/Projects/CheckFordatevalidation',
        type: 'POST',
        data: {
            timestamp: encryptData(timestamp),
            projId: encryptData(projid)
        },
        success: function (response) {

            if (!response.success) {
                Swal.fire("Warning", response.message, "warning");

                // Set current date/time
                let now = new Date();

                let formattedDate =
                    now.getFullYear() + '-' +
                    String(now.getMonth() + 1).padStart(2, '0') + '-' +
                    String(now.getDate()).padStart(2, '0') + 'T' +
                    String(now.getHours()).padStart(2, '0') + ':' +
                    String(now.getMinutes()).padStart(2, '0');

                input.val(formattedDate);
            }
        },
        error: function () {
            Swal.fire("Error", "Something went wrong!", "error");
        }
    });
  
});