`timescale 1ns/1ps
module hdlgen_wht8_demo (input wire clk, input wire rst, input wire in_valid,
    input wire signed [15:0] in_0,
    input wire signed [15:0] in_1,
    input wire signed [15:0] in_2,
    input wire signed [15:0] in_3,
    input wire signed [15:0] in_4,
    input wire signed [15:0] in_5,
    input wire signed [15:0] in_6,
    input wire signed [15:0] in_7,
    output reg out_valid,
    output reg signed [18:0] out_0,
    output reg signed [18:0] out_1,
    output reg signed [18:0] out_2,
    output reg signed [18:0] out_3,
    output reg signed [18:0] out_4,
    output reg signed [18:0] out_5,
    output reg signed [18:0] out_6,
    output reg signed [18:0] out_7
);
    wire signed [18:0] s0_0 = {{3{in_0[15]}}, in_0};
    wire signed [18:0] s0_1 = {{3{in_1[15]}}, in_1};
    wire signed [18:0] s0_2 = {{3{in_2[15]}}, in_2};
    wire signed [18:0] s0_3 = {{3{in_3[15]}}, in_3};
    wire signed [18:0] s0_4 = {{3{in_4[15]}}, in_4};
    wire signed [18:0] s0_5 = {{3{in_5[15]}}, in_5};
    wire signed [18:0] s0_6 = {{3{in_6[15]}}, in_6};
    wire signed [18:0] s0_7 = {{3{in_7[15]}}, in_7};
    wire signed [18:0] s1_0 = s0_0 + s0_1;
    wire signed [18:0] s1_1 = s0_0 - s0_1;
    wire signed [18:0] s1_2 = s0_2 + s0_3;
    wire signed [18:0] s1_3 = s0_2 - s0_3;
    wire signed [18:0] s1_4 = s0_4 + s0_5;
    wire signed [18:0] s1_5 = s0_4 - s0_5;
    wire signed [18:0] s1_6 = s0_6 + s0_7;
    wire signed [18:0] s1_7 = s0_6 - s0_7;
    wire signed [18:0] s2_0 = s1_0 + s1_2;
    wire signed [18:0] s2_2 = s1_0 - s1_2;
    wire signed [18:0] s2_1 = s1_1 + s1_3;
    wire signed [18:0] s2_3 = s1_1 - s1_3;
    wire signed [18:0] s2_4 = s1_4 + s1_6;
    wire signed [18:0] s2_6 = s1_4 - s1_6;
    wire signed [18:0] s2_5 = s1_5 + s1_7;
    wire signed [18:0] s2_7 = s1_5 - s1_7;
    wire signed [18:0] s3_0 = s2_0 + s2_4;
    wire signed [18:0] s3_4 = s2_0 - s2_4;
    wire signed [18:0] s3_1 = s2_1 + s2_5;
    wire signed [18:0] s3_5 = s2_1 - s2_5;
    wire signed [18:0] s3_2 = s2_2 + s2_6;
    wire signed [18:0] s3_6 = s2_2 - s2_6;
    wire signed [18:0] s3_3 = s2_3 + s2_7;
    wire signed [18:0] s3_7 = s2_3 - s2_7;
    always @(posedge clk) begin
        if (rst) begin out_valid <= 1'b0;
            out_0 <= 19'sd0;
            out_1 <= 19'sd0;
            out_2 <= 19'sd0;
            out_3 <= 19'sd0;
            out_4 <= 19'sd0;
            out_5 <= 19'sd0;
            out_6 <= 19'sd0;
            out_7 <= 19'sd0;
        end else begin out_valid <= in_valid;
            out_0 <= s3_0;
            out_1 <= s3_1;
            out_2 <= s3_2;
            out_3 <= s3_3;
            out_4 <= s3_4;
            out_5 <= s3_5;
            out_6 <= s3_6;
            out_7 <= s3_7;
        end
    end
endmodule
