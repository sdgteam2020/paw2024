function GetProjHold(ProjId) {

    let listItem = "";
    let listItemc = "";

    let userdata = {
        "ProjId": ProjId
    };
    let encrypted_payload = encryptData(userdata)
    $.ajax({
        url: '/Home/GetProjHoldStatus',
        contentType: 'application/x-www-form-urlencoded',
        data: { encrypted_payload: encrypted_payload },
        type: 'POST',
        success: function (response) {
          
            if (response != "null" && response != null) {

                if (response == -1) {
                    Swal.fire({ text: "" });
                } else if (response == 0) {

                } else {
                    let count = 1;
                    let countc = 1;

                    if ($.fn.dataTable.isDataTable('#tblprojhold')) {
                        $('#tblprojhold').DataTable().clear().destroy();
                    }

                    const labels = [];
                    const totals = [];
                    const totalsForlabel = [];
                    const labelscmd = [];
                    const totalscmd = [];
                    const totalsForlabelcmd = [];
                    let colorscmd = [];

                    let cmtunit = [1, 3, 4, 5,2,4105,4106];

                    let responseforchart = response
                        .filter(function (elements) {
                            return elements.isComment == false;
                        })
                        .sort(function (a, b) {
                            if (a.statusId === b.statusId) {
                                return a.tounitId - b.tounitId;
                            }
                            return a.statusId - b.statusId;
                        });

                    let totalTimeSpentData = calculateTotalTime(responseforchart);

                    totalTimeSpentData.forEach(function (item) {
                        labels.push(item.tounit);
                        totals.push(item.totalTimeSpent);
                        totalsForlabel.push(convertMinutesToAgo(item.totalTimeSpent));
                    });

                    for (let j = response.length - 1; j >= 0; j--) {
                        if (cmtunit.includes(response[j].tounitId)) {
                            if (response[j].isComment == true) {

                                if (response[j].firstStkStatus == "Accepted" || response[j].approvedStatusId == 1) {

                                    colorscmd.push("#008000");
                                    totalsForlabelcmd.push("Approved\n" + DateCalculateago(response[j].timeStampfrom, response[j].firstActionDate));
                                    totalscmd.push(DateCalculateagoForChart(response[j].timeStampfrom, response[j].firstActionDate));
                                }
                                else if (response[j].firstStkStatus == "Rejected") {
                                    colorscmd.push("#f96161");
                                    totalscmd.push(DateCalculateagoForChart(response[j].timeStampfrom, response[j].firstActionDate));
                                    totalsForlabelcmd.push(response[j].firstStkStatus + "\n" + DateCalculateago(response[j].timeStampfrom, response[j].firstActionDate));
                                }
                                else if (response[j].firstStkStatus == "Obsn") {
                                    colorscmd.push("#fbbb4b");
                                    totalscmd.push(DateCalculateagoForChart(response[j].timeStampfrom, response[j].firstActionDate));
                                    totalsForlabelcmd.push(response[j].firstStkStatus + "\n" + DateCalculateago(response[j].timeStampfrom, response[j].firstActionDate));
                                }
                                else if (response[j].firstStkStatus == "Info") {
                                    colorscmd.push("#73a3f9");
                                    totalsForlabelcmd.push(response[j].firstStkStatus + "\n" + DateCalculateago(response[j].timeStampfrom, response[j].firstActionDate));
                                    totalscmd.push(DateCalculateagoForChart(response[j].timeStampfrom, response[j].firstActionDate));
                                }
                                else {
                                    colorscmd.push("#FF0000");
                                    totalsForlabelcmd.push("Pending\n" + DateCalculateago(response[j].timeStampfrom, response[j].timeStampTo));
                                    totalscmd.push(DateCalculateagoForChart(response[j].timeStampfrom, response[j].timeStampTo));
                                }

                                labelscmd.push(response[j].status + '(' + response[j].tounit + ')');

                            }
                            else {
                                $("#Recddt").html(" ");
                            }
                        }
                    }

                    for (let j = 0; j < response.length; j++) {
                        if (response[j].isComment == false) {

                            if (response[j].isComplete == false) {
                                if (response[j].undoRemarks != null)
                                    listItem += '<tr class="table-success">';
                                else
                                    listItem += '<tr class="table-danger">';
                            }
                            else
                                listItem += '<tr class="table-success">';

                            listItem += '<td class="align-middle text-center">' + count + '</td>';
                            listItem += '<td class="align-middle">' + response[j].fromunit + '</td>';

                            if (response[j].tounit != null)
                                listItem += '<td class="align-middle">' + response[j].tounit + '</td>';
                            else
                                listItem += '<td class="align-middle">--</td>';

                            if (response[j].status != null) {
                                if (response[j].isComment == false)
                                    listItem += '<td class="align-middle">' + response[j].status + '</td>';
                                else
                                    listItem += '<td class="align-middle">' + response[j].tounit + ' For Comments</td>';
                            }
                            else
                                listItem += '<td class="align-middle">--</td>';

                            if (response[j].action != null)
                                listItem += '<td class="align-middle">' + response[j].action + '</td>';
                            else
                                listItem += '<td class="align-middle">--</td>';

                            listItem += '<td class="align-middle">' + DateFormateddMMyyyyhhmmss(response[j].timeStampfrom) + '</td>';

                            if (response[j].isComment == false)
                                listItem += '<td class="align-middle">' + DateFormateddMMyyyyhhmmss(response[j].timeStampTo) + '</td>';
                            else if (response[j].isComment == true)
                                listItem += '<td class="align-middle">' + DateFormateddMMyyyyhhmmss(response[j].timeStampTo) + '</td>';

                            listItem += '<td class="align-middle">' + DateCalculateago(response[j].timeStampfrom, response[j].timeStampTo) + '</td>';

                            listItem += '</tr>';
                            count++;

                        }
                        else {
                            let commentRecdt = DateFormateddMMyyyyhhmmss(response[j].timeStampfrom);
                            $("#Recddt").html(" (Project is FWD by DDGIT On " + commentRecdt + ")");

                            if (response[j].stkStauts === "Accepted") {
                                listItemc += '<tr class="table-success">';
                            }
                            else if (response[j].stkStauts === "Info") {
                                listItemc += '<tr class="table-primary">';
                            }
                            else if (response[j].stkStauts === "Obsn") {
                                listItemc += '<tr class="table-warning">';
                            }
                            else {
                                listItemc += '<tr class="table-danger">';
                            }

                            listItemc += '<td class="align-middle text-center">' + countc + '</td>';

                            if (response[j].tounit != null)
                                listItemc += '<td class="align-middle">' + response[j].tounit + '</td>';
                            else
                                listItemc += '<td class="align-middle">--</td>';

                            if (response[j].status != null) {
                                if (response[j].isComment == false)
                                    listItemc += '<td class="align-middle">' + response[j].status + '</td>';
                                else
                                    listItemc += '<td class="align-middle">' + response[j].tounit + ' For Parallel Comments</td>';
                            }
                            else
                                listItemc += '<td class="align-middle">--</td>';

                            if (response[j].stkStauts != null) {
                                listItemc += '<td class="align-middle">' + response[j].stkStauts + '</td>';
                            }
                            else {
                                listItemc += '<td class="align-middle">Pending</td>';
                            }

                            if (response[j].isComment == false)
                                listItemc += '<td class="align-middle">' + DateFormateddMMyyyyhhmmss(response[j].timeStampTo) + '</td>';
                            else if (response[j].isComment == true)
                                listItemc += '<td class="align-middle">' + DateFormateddMMyyyyhhmmss(response[j].timeStampTo) + '</td>';

                            if (response[j].isComplete == true) {
                                listItemc += '<td class="align-middle">' + DateCalculateago(response[j].timeStampfrom, response[j].timeStampTo) + '</td>';
                            }
                            else {
                                listItemc += '<td class="align-middle">' + DateCalculateago(response[j].timeStampfrom, response[j].timeStampTo) + '</td>';
                            }

                            if (response[j].approvedStatusId == 1) {
                                listItemc += '<td class="align-middle">' +
                                    "(" + DateFormateddMMyyyyhhmmss(response[j].approveddate) + ")   " +
                                    '<div class="ph-ok-dot">✔</div>' +
                                    '</td>';
                            } else if (response[j].rejectedDt != null) {
                                listItemc += '<td class="align-middle ">' + "(" + DateFormateddMMyyyyhhmmss(response[j].rejectedDt) + ")   " + '<img src="/assets/images/icons/Cross_red_circle.png" width="22" height="22" alt="Readed"></td>';
                            }
                            else {
                                listItemc += '<td class="align-middle">--</td>';
                            }

                            listItemc += '</tr>';
                            countc++;
                        }
                    }

                    $("#DetailBodyholdComments").html(listItemc);
                    $("#DetailBodyhold").html(listItem);

                    initializeDataTable('#tblprojComments');
                    initializeDataTable('#tblprojhold');

                    const colors = [
                        "#73a3f9", "#fbbb4b", "#c3cad4", "#48d0ad", "#a88bfa",
                        "#4ee17e", "#fee47d", "#f76e6e", "#8f88f9", "#3edfd0",
                        "#f9cb48", "#d7aaff", "#4fd4ff", "#faa4a4", "#a6eb48",
                        "#faa6d6", "#c6b4ff", "#40dff4", "#fa4d78", "#a285ff"
                    ];

                    bindProjHoldChart(labels, totals, totalsForlabel, colors);
                   
                    bindProjHoldCommentsChart(labelscmd, totalscmd, totalsForlabelcmd, colorscmd);
                }
            }
        },
        error: function (result) {
            Swal.fire({ text: "" });
        }
    });
}
let projHoldChart;
function bindProjHoldChart(labels, totals, totalsForlabel, colors) {
    // If chart already exists, destroy it before creating new
    if (projHoldChart) {
        projHoldChart.destroy();
    }

    // Create new chart
    projHoldChart = new Chart(document.getElementById('ProjHoldHistoryChart'), {
        type: 'bar',
        data: {
            labels: labels,
            datasets: [{
                label: 'Projects',
                backgroundColor: colors,
                data: totals,
                barThickness: 50,
            }]
        },
        options: {
            scales: {
                y: {
                    beginAtZero: true,
                    ticks: {
                        callback: function (value) {

                            var days = Math.floor(value / (24 * 60));
                            var hours = Math.floor((value % (24 * 60)) / 60);

                            return days + "d " + hours + "h";
                        }
                    }
                }
            },
            plugins: {
                title: {
                    display: true,
                    /*text: 'Project Hold History (in Hours.Minute)'*/
                },
                legend: { display: false },
                datalabels: {
                    anchor: 'end',
                    align: 'top',
                    color: '#000',
                    innerWidth: 0,
                    font: {
                        weight: 'bold'
                    }, formatter: function (value, context) {
                        // Use value from holdLabels array by index
                        return totalsForlabel[context.dataIndex];
                    }
                }
            }
        },
        plugins: [ChartDataLabels]
    });
}
let projHoldChartcomment;
function bindProjHoldCommentsChart(labels, totals, totalsForlabel, colors) {

    // If chart already exists, destroy it before creating new
    if (projHoldChartcomment) {
        projHoldChartcomment.destroy();
    }

    // Create new chart
    projHoldChartcomment = new Chart(document.getElementById('ProjHoldHistoryCommentChart'), {
        type: 'bar',
        data: {
            labels: labels,
            datasets: [{
                label: 'Projects',
                backgroundColor: colors,
                data: totals,
                barThickness: 50,
            }]
        },

        options: {
            scales: {
                y: {
                    beginAtZero: true,

                    title: {
                        display: true,
                        text: "Duration (Days and Hours)"
                    },

                    ticks: {
                        callback: function (value) {

                            var totalHours = Number(value) || 0;

                            var days = Math.floor(totalHours / 24);
                            var hours = Math.floor(totalHours % 24);

                            if (days > 0) {
                                return days + "d " + hours + "h";
                            }

                            return hours + "h";
                        }
                    }
                }
            },
            plugins: {
                title: {
                    display: true,
                    /*text: 'Project Hold History (in Hours.Minute)'*/
                },
                legend: { display: false },
                datalabels: {
                    anchor: 'end',
                    align: 'top',
                    color: '#000',
                    innerWidth: 0,
                    font: {
                        weight: 'bold'
                    },
                    textAlign: "center",
                    formatter: function (value, context) {
                        // Use value from holdLabels array by index
                        return totalsForlabel[context.dataIndex];
                    }
                }
            }
        },
        plugins: [ChartDataLabels]
    });
}
function calculateTotalTime(response) {
    const result = {};

    response.forEach(entry => {
        const fromMs = new Date(entry.timeStampfrom).getTime();
        const toMs = entry.timeStampTo
            ? new Date(entry.timeStampTo).getTime()
            : Date.now();

        if (!Number.isFinite(fromMs) || !Number.isFinite(toMs)) {
            return;
        }

        const timeSpent = Math.max(0, (toMs - fromMs) / 60000);
        const key = `${entry.tounitId}_${entry.tounit}`;

        result[key] = (result[key] || 0) + timeSpent;
    });

    return Object.entries(result).map(([key, totalTimeSpent]) => {
        const [tounitId, tounit] = key.split('_');
        return {
            tounitId: Number(tounitId),
            tounit,
            totalTimeSpent
        };
    });
}
function convertMinutesToAgo(minutes) {
    if (minutes == null || isNaN(minutes) || minutes < 0) {
        minutes = 0;
    }
    const totalHours = minutes / 60;
    const remainingMinutes = minutes % 60;

    let ago = "";
    let formatted;
    if (totalHours >= 8760) {
        const days = Math.round(totalHours / 24);
        const hours = Math.round(totalHours % 24);  // Remaining hours after extracting days
        formatted = `${hours.toString().padStart(2, '0')}:${Math.round(remainingMinutes).toString().padStart(2, '0')}`;
        const daysforyear = `${days} Days`;



        const years = Math.round(totalHours / 8760);  // 8760 hours in a year
        formatted = `${Math.round(totalHours).toString().padStart(3, '0')}:${Math.round(remainingMinutes).toString().padStart(2, '0')}`;
        ago = `${years} Years (${daysforyear})`;
    }
    else if (totalHours >= 730) {
        const days = Math.round(totalHours / 24);
        const hours = Math.round(totalHours % 24);  // Remaining hours after extracting days
        formatted = `${hours.toString().padStart(2, '0')}:${Math.round(remainingMinutes).toString().padStart(2, '0')}`;
        ago = `${days} Days`;
    }
    else if (totalHours >= 24) {
        const days = Math.round(totalHours / 24);
        const hours = Math.round(totalHours % 24);  // Remaining hours after extracting days
        formatted = `${hours.toString().padStart(2, '0')}:${Math.round(remainingMinutes).toString().padStart(2, '0')}`;
        ago = `${days} Days`;
    }
    else {
        if (minutes == 0) {
            ago = "Till Now"
        }
        else {
            formatted = `${Math.floor(totalHours).toString().padStart(2, '0')}:${Math.floor(remainingMinutes).toString().padStart(2, '0')}`;
            ago = `${formatted} Min`;
        }
    }


    return ago;
}




